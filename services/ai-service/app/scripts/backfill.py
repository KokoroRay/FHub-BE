import logging
import sys
import psycopg2
from psycopg2.extras import RealDictCursor
from qdrant_client.http import models
from app.core.config import settings
from app.engine.chunker import chunk_text
from app.engine.embedder import get_embedder
from app.vector_db.qdrant_client import get_qdrant_service, generate_point_id, generate_chunk_point_id

# Cấu hình logging cho script backfill dữ liệu ban đầu
logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(name)s: %(message)s",
)
logger = logging.getLogger("ai_service.backfill")


# Mở kết nối PostgreSQL tới đúng DB riêng của từng microservice (kiến trúc 7 Database-per-Service)
# Hỗ trợ cả Production Kubernetes (pgbouncer-svc:6432 -> *_db với scoped secret riêng)
# lẫn Local Docker Compose (DB_HOST:5432 -> postgres phân tách theo schema).
def get_service_db_connection(service_key: str):
    key = service_key.upper()
    host = getattr(settings, f"DB_{key}_HOST", "") or settings.DB_HOST
    port = getattr(settings, f"DB_{key}_PORT", 0) or settings.DB_PORT
    user = getattr(settings, f"DB_{key}_USER", "") or settings.DB_USER
    password = getattr(settings, f"DB_{key}_PASSWORD", "") or settings.DB_PASSWORD
    dbname = getattr(settings, f"DB_{key}_NAME", "") or settings.DB_NAME
    return psycopg2.connect(
        host=host,
        port=port,
        user=user,
        password=password,
        dbname=dbname,
        cursor_factory=RealDictCursor,
    )


def get_content_db_connection():
    return get_service_db_connection("CONTENT")


def get_taxonomy_db_connection():
    return get_service_db_connection("TAXONOMY")


def get_profile_db_connection():
    return get_service_db_connection("PROFILE")


def get_identity_db_connection():
    return get_service_db_connection("IDENTITY")


# Backfill toàn bộ câu hỏi chưa bị xóa từ Content.Questions (content_db) lên Qdrant
def backfill_questions(qdrant, embedder):
    logger.info("--- Backfilling Questions from Content.Questions (content_db) ---")
    # Bước 1: Đọc danh sách câu hỏi hợp lệ từ Content DB riêng biệt
    conn = get_content_db_connection()
    try:
        with conn.cursor() as cur:
            cur.execute("""
                SELECT "QuestionId", "Title", "Body", "CourseId", "AuthorUserId", "Status", "CreatedAt"
                FROM "Content"."Questions"
                WHERE "DeletedAt" IS NULL AND "Status" IN ('OPEN', 'RESOLVED')
            """)
            questions = cur.fetchall()
    finally:
        conn.close()

    logger.info("Found %d questions.", len(questions))
    if not questions:
        return

    # Bước 2: Ghép tiêu đề + nội dung rút gọn và tạo Vector Embedding hàng loạt
    texts = [f"Câu hỏi: {q['Title']}\n{(q['Body'] or '')[:1500]}" for q in questions]
    vectors = embedder.embed_documents(texts)

    # Bước 3: Đóng gói PointStruct kèm Payload và upsert hàng loạt vào Qdrant
    points = []
    for q, vec in zip(questions, vectors):
        qid = q["QuestionId"]
        points.append(
            models.PointStruct(
                id=generate_point_id("QUESTION", qid),
                vector=vec,
                payload={
                    "entity_type": "QUESTION",
                    "entity_id": qid,
                    "title": q["Title"],
                    "content_snippet": (q["Body"] or "")[:200],
                    "course_id": q["CourseId"],
                    "author_user_id": q["AuthorUserId"],
                    "status": q["Status"] or "OPEN",
                    "created_at": str(q["CreatedAt"]) if q["CreatedAt"] else None,
                },
            )
        )
    qdrant.upsert_batch(points)
    logger.info("Questions backfill finished. Total: %d", len(points))


# Backfill hồ sơ người dùng công khai bằng cách truy vấn tách biệt profile_db & identity_db rồi ghép theo UserId
def backfill_users(qdrant, embedder):
    logger.info("--- Backfilling Users from Profile.UserProfiles (profile_db) & Identity.Users (identity_db) ---")
    # Bước 1a: Đọc hồ sơ công khai từ Profile DB riêng biệt (không cross-DB JOIN)
    profile_conn = get_profile_db_connection()
    try:
        with profile_conn.cursor() as cur:
            cur.execute("""
                SELECT "UserId", "FullName", "DisplayName", "Bio", "AvatarUrl",
                       "CampusId", "MajorId", "ProfileVisibility"
                FROM "Profile"."UserProfiles"
                WHERE "DeletedAt" IS NULL AND ("ProfileVisibility" = 'PUBLIC' OR "ProfileVisibility" IS NULL)
            """)
            profiles = cur.fetchall()
    finally:
        profile_conn.close()

    logger.info("Found %d public user profiles.", len(profiles))
    if not profiles:
        return

    # Bước 1b: Đọc thông tin định danh từ Identity DB riêng biệt và ghép in-memory theo UserId
    user_ids = [p["UserId"] for p in profiles]
    identity_by_user_id = {}
    identity_conn = get_identity_db_connection()
    try:
        with identity_conn.cursor() as cur:
            cur.execute(
                """
                SELECT "UserId", "StudentCode", "Email", "AccountStatus"
                FROM "Identity"."Users"
                WHERE "UserId" = ANY(%s)
                """,
                (user_ids,),
            )
            for row in cur.fetchall():
                identity_by_user_id[row["UserId"]] = row
    finally:
        identity_conn.close()

    users = []
    for p in profiles:
        ident = identity_by_user_id.get(p["UserId"], {})
        merged = dict(p)
        merged["StudentCode"] = ident.get("StudentCode")
        merged["Email"] = ident.get("Email")
        merged["AccountStatus"] = ident.get("AccountStatus")
        users.append(merged)

    # Bước 2: Tổng hợp văn bản mô tả sinh viên và tạo Vector Embedding
    texts = []
    for u in users:
        fname = u["FullName"] or ""
        dname = u["DisplayName"] or ""
        scode = u["StudentCode"] or ""
        email = u.get("Email") or ""
        bio = u["Bio"] or ""
        texts.append(f"Sinh viên: {fname} ({dname}) - Mã SV: {scode} - Email: {email}. Giới thiệu: {bio}")

    vectors = embedder.embed_documents(texts)

    # Bước 3: Đóng gói PointStruct kèm metadata (campus_id, major_id, student_code) và upsert
    points = []
    for u, vec in zip(users, vectors):
        uid = u["UserId"]
        points.append(
            models.PointStruct(
                id=generate_point_id("USER", uid),
                vector=vec,
                payload={
                    "entity_type": "USER",
                    "entity_id": uid,
                    "title": u["FullName"] or u.get("Email"),
                    "full_name": u["FullName"],
                    "display_name": u["DisplayName"],
                    "student_code": u["StudentCode"],
                    "email": u.get("Email"),
                    "content_snippet": (u["Bio"] or "")[:200],
                    "avatar_url": u["AvatarUrl"],
                    "campus_id": u["CampusId"],
                    "major_id": u["MajorId"],
                    "status": u["AccountStatus"] or "ACTIVE",
                },
            )
        )
    qdrant.upsert_batch(points)
    logger.info("Users backfill finished. Total: %d", len(points))


# Backfill toàn bộ danh mục môn học từ Taxonomy.Course (taxonomy_db) theo từng batch
def backfill_courses(qdrant, embedder):
    logger.info("--- Backfilling Courses from Taxonomy.Course (taxonomy_db) ---")
    # Bước 1: Đọc toàn bộ danh sách môn học từ Taxonomy DB riêng biệt
    conn = get_taxonomy_db_connection()
    try:
        with conn.cursor() as cur:
            cur.execute("""
                SELECT "CourseId", "CourseCode", "CourseName", "Description", "IsActive"
                FROM "Taxonomy"."Course"
                WHERE "IsActive" = true
            """)
            courses = cur.fetchall()
    finally:
        conn.close()

    logger.info("Found %d courses.", len(courses))
    # Bước 2: Chia nhỏ theo batch_size để tạo Embedding và upsert dần vào Qdrant
    batch_size = 32
    total_indexed = 0

    for i in range(0, len(courses), batch_size):
        batch = courses[i : i + batch_size]
        texts = []
        for c in batch:
            code = c["CourseCode"] or ""
            name = c["CourseName"] or ""
            desc = c["Description"] or ""
            texts.append(f"Môn học: {code} - {name}\nMô tả: {desc}")

        vectors = embedder.embed_documents(texts)
        points = []
        for c, vec in zip(batch, vectors):
            cid = c["CourseId"]
            point_id = generate_point_id("COURSE", cid)
            points.append(
                models.PointStruct(
                    id=point_id,
                    vector=vec,
                    payload={
                        "entity_type": "COURSE",
                        "entity_id": cid,
                        "title": f"{c['CourseCode']} - {c['CourseName']}",
                        "course_code": c["CourseCode"],
                        "course_name": c["CourseName"],
                        "content_snippet": (c["Description"] or "")[:200],
                        "status": "ACTIVE" if c.get("IsActive", True) else "INACTIVE",
                    },
                )
            )
        qdrant.upsert_batch(points)
        total_indexed += len(points)
        logger.info("Indexed %d / %d courses...", total_indexed, len(courses))

    logger.info("Courses backfill finished. Total: %d", total_indexed)


# Backfill quy trình học tập từ Content.Workflows (content_db) lên Qdrant
def backfill_workflows(qdrant, embedder):
    logger.info("--- Backfilling Workflows from Content.Workflows (content_db) ---")
    conn = get_content_db_connection()
    try:
        with conn.cursor() as cur:
            cur.execute("""
                SELECT "WorkflowId", "Title", "Description", "CourseId", "AuthorUserId", "Status", "CreatedAt"
                FROM "Content"."Workflows"
                WHERE "DeletedAt" IS NULL AND "Status" = 'PUBLISHED'
            """)
            workflows = cur.fetchall()
    finally:
        conn.close()

    logger.info("Found %d published workflows.", len(workflows))
    if not workflows:
        return

    texts = [f"Quy trình học tập: {w['Title']}\n{(w['Description'] or '')[:1500]}" for w in workflows]
    vectors = embedder.embed_documents(texts)

    points = []
    for w, vec in zip(workflows, vectors):
        wid = w["WorkflowId"]
        points.append(
            models.PointStruct(
                id=generate_point_id("WORKFLOW", wid),
                vector=vec,
                payload={
                    "entity_type": "WORKFLOW",
                    "entity_id": wid,
                    "title": w["Title"],
                    "content_snippet": (w["Description"] or "")[:200],
                    "course_id": w["CourseId"],
                    "author_user_id": w["AuthorUserId"],
                    "status": "PUBLISHED",
                    "created_at": str(w["CreatedAt"]) if w["CreatedAt"] else None,
                },
            )
        )
    qdrant.upsert_batch(points)
    logger.info("Workflows backfill finished. Total: %d", len(points))


# Hàm hỗ trợ chunk hóa và upsert hàng loạt vào collection RAG
def _index_rag_items(qdrant, embedder, items, batch_size: int = 32):
    """items: list of (entity_type, entity_id, header, body, base_payload)"""
    pending_chunks = []
    for entity_type, entity_id, header, body, base_payload in items:
        chunks = chunk_text(
            body or "",
            header=header,
            chunk_size=settings.RAG_CHUNK_SIZE,
            chunk_overlap=settings.RAG_CHUNK_OVERLAP,
        )
        for idx, ch in enumerate(chunks):
            pending_chunks.append((entity_type, int(entity_id), idx, ch, base_payload))

    total = 0
    for i in range(0, len(pending_chunks), batch_size):
        batch = pending_chunks[i : i + batch_size]
        vectors = embedder.embed_documents([b[3] for b in batch], batch_size=batch_size)
        points = []
        for (etype, eid, idx, ch_text, payload), vec in zip(batch, vectors):
            points.append(
                models.PointStruct(
                    id=generate_chunk_point_id(etype, eid, idx),
                    vector=vec,
                    payload={
                        **payload,
                        "entity_type": etype,
                        "entity_id": eid,
                        "chunk_index": idx,
                        "chunk_text": ch_text,
                    },
                )
            )
        qdrant.upsert_rag_batch(points)
        total += len(points)
    return total


# Backfill toàn bộ dữ liệu học thuật (Articles, Questions+Answers, StudyMaterials, Courses, Workflows) vào collection RAG
def run_rag_backfill():
    logger.info("=== Starting RAG Chunks Backfill to Qdrant (%s) ===", settings.QDRANT_RAG_COLLECTION)
    qdrant = get_qdrant_service()
    qdrant.ensure_rag_collection()
    embedder = get_embedder()

    # 1. Articles + Questions (kèm Answers nếu có) + StudyMaterials + Workflows từ content_db
    try:
        conn = get_content_db_connection()
        try:
            with conn.cursor() as cur:
                # 1a. Articles
                cur.execute("""
                    SELECT "ArticleId", "Title", "Summary", "Content", "AuthorUserId", "Status", "CreatedAt"
                    FROM "Content"."Articles"
                    WHERE "DeletedAt" IS NULL AND "Status" = 'PUBLISHED'
                """)
                articles = cur.fetchall()
                art_items = [
                    (
                        "ARTICLE",
                        a["ArticleId"],
                        f"Bài viết: {a['Title']}",
                        f"{a.get('Summary') or ''}\n\n{a.get('Content') or ''}",
                        {
                            "title": a["Title"],
                            "content_snippet": (a.get("Summary") or a.get("Content") or "")[:200],
                            "author_user_id": a.get("AuthorUserId"),
                            "status": "PUBLISHED",
                            "created_at": str(a["CreatedAt"]) if a.get("CreatedAt") else None,
                        },
                    )
                    for a in articles
                ]
                logger.info("RAG Articles chunks indexed: %d", _index_rag_items(qdrant, embedder, art_items))

                # 1b. Questions + Accepted/Top Answers
                cur.execute("""
                    SELECT "QuestionId", "Title", "Body", "CourseId", "AuthorUserId", "Status", "CreatedAt"
                    FROM "Content"."Questions"
                    WHERE "DeletedAt" IS NULL AND "Status" IN ('OPEN', 'RESOLVED')
                """)
                questions = cur.fetchall()

                answers_by_qid = {}
                try:
                    cur.execute("""
                        SELECT "QuestionId", "Body", "IsAccepted"
                        FROM "Content"."Answers"
                        WHERE "DeletedAt" IS NULL
                        ORDER BY "IsAccepted" DESC, "CreatedAt" ASC
                    """)
                    for ans in cur.fetchall():
                        answers_by_qid.setdefault(ans["QuestionId"], []).append(ans)
                except Exception as ae:
                    logger.warning("Could not fetch Answers for RAG enrichment: %s", ae)

                q_items = []
                for q in questions:
                    qid = q["QuestionId"]
                    ans_list = answers_by_qid.get(qid, [])[:3]
                    ans_text = "\n\n".join(
                        f"{'[Câu trả lời được duyệt] ' if a.get('IsAccepted') else '[Trả lời] '}{a.get('Body') or ''}"
                        for a in ans_list
                    )
                    full_body = f"{q.get('Body') or ''}\n\n{ans_text}".strip()
                    q_items.append(
                        (
                            "QUESTION",
                            qid,
                            f"Câu hỏi thảo luận: {q['Title']}",
                            full_body,
                            {
                                "title": q["Title"],
                                "content_snippet": (q.get("Body") or "")[:200],
                                "course_id": q.get("CourseId"),
                                "author_user_id": q.get("AuthorUserId"),
                                "status": q.get("Status") or "OPEN",
                                "created_at": str(q["CreatedAt"]) if q.get("CreatedAt") else None,
                            },
                        )
                    )
                logger.info("RAG Questions chunks indexed: %d", _index_rag_items(qdrant, embedder, q_items))

                # 1c. StudyMaterials
                try:
                    cur.execute("""
                        SELECT "MaterialId", "Title", "Description", "CourseId", "MaterialType", "Status", "CreatedAt"
                        FROM "Content"."StudyMaterials"
                        WHERE "DeletedAt" IS NULL AND "Status" = 'PUBLISHED'
                    """)
                    materials = cur.fetchall()
                    mat_items = [
                        (
                            "STUDY_MATERIAL",
                            m["MaterialId"],
                            f"Tài liệu môn học ({m.get('MaterialType') or 'FILE'}): {m['Title']}",
                            m.get("Description") or m["Title"],
                            {
                                "title": m["Title"],
                                "content_snippet": (m.get("Description") or "")[:200],
                                "course_id": m.get("CourseId"),
                                "material_type": m.get("MaterialType"),
                                "status": "PUBLISHED",
                                "created_at": str(m["CreatedAt"]) if m.get("CreatedAt") else None,
                            },
                        )
                        for m in materials
                    ]
                    logger.info("RAG StudyMaterials chunks indexed: %d", _index_rag_items(qdrant, embedder, mat_items))
                except Exception as me:
                    logger.warning("RAG StudyMaterials backfill skipped: %s", me)

                # 1d. Workflows
                cur.execute("""
                    SELECT "WorkflowId", "Title", "Description", "CourseId", "AuthorUserId", "Status", "CreatedAt"
                    FROM "Content"."Workflows"
                    WHERE "DeletedAt" IS NULL AND "Status" = 'PUBLISHED'
                """)
                workflows = cur.fetchall()
                wf_items = [
                    (
                        "WORKFLOW",
                        w["WorkflowId"],
                        f"Quy trình học tập: {w['Title']}",
                        w.get("Description") or w["Title"],
                        {
                            "title": w["Title"],
                            "content_snippet": (w.get("Description") or "")[:200],
                            "course_id": w.get("CourseId"),
                            "author_user_id": w.get("AuthorUserId"),
                            "status": "PUBLISHED",
                            "created_at": str(w["CreatedAt"]) if w.get("CreatedAt") else None,
                        },
                    )
                    for w in workflows
                ]
                logger.info("RAG Workflows chunks indexed: %d", _index_rag_items(qdrant, embedder, wf_items))
        finally:
            conn.close()
    except Exception as e:
        logger.error("Failed RAG backfill from content_db: %s", e)

    # 2. Courses từ taxonomy_db
    try:
        conn = get_taxonomy_db_connection()
        try:
            with conn.cursor() as cur:
                cur.execute("""
                    SELECT "CourseId", "CourseCode", "CourseName", "Description", "IsActive"
                    FROM "Taxonomy"."Course"
                    WHERE "IsActive" = true
                """)
                courses = cur.fetchall()
                course_items = [
                    (
                        "COURSE",
                        c["CourseId"],
                        f"Môn học {c.get('CourseCode') or ''} - {c.get('CourseName') or ''}",
                        c.get("Description") or f"Môn học {c.get('CourseCode') or ''} ({c.get('CourseName') or ''})",
                        {
                            "title": f"{c.get('CourseCode') or ''} - {c.get('CourseName') or ''}",
                            "course_code": c.get("CourseCode"),
                            "course_name": c.get("CourseName"),
                            "content_snippet": (c.get("Description") or "")[:200],
                            "status": "ACTIVE",
                        },
                    )
                    for c in courses
                ]
                logger.info("RAG Courses chunks indexed: %d", _index_rag_items(qdrant, embedder, course_items))
        finally:
            conn.close()
    except Exception as e:
        logger.error("Failed RAG backfill from taxonomy_db: %s", e)

    logger.info("=== RAG Chunks Backfill Complete! ===")


# Hàm điều phối quá trình backfill toàn bộ dữ liệu ban đầu vào Qdrant
def run_backfill():
    logger.info("=== Starting Initial Data Backfill to Qdrant ===")
    qdrant = get_qdrant_service()
    qdrant.ensure_collection()
    qdrant.ensure_rag_collection()
    embedder = get_embedder()

    # 1. Backfill câu hỏi (dữ liệu nhỏ, xử lý nhanh)
    try:
        backfill_questions(qdrant, embedder)
    except Exception as e:
        logger.error("Failed backfilling questions: %s", e)

    # 2. Backfill hồ sơ người dùng (dữ liệu nhỏ, xử lý nhanh)
    try:
        backfill_users(qdrant, embedder)
    except Exception as e:
        logger.error("Failed backfilling users: %s", e)

    # 3. Backfill môn học (dữ liệu lớn, xử lý theo batch)
    try:
        backfill_courses(qdrant, embedder)
    except Exception as e:
        logger.error("Failed backfilling courses: %s", e)

    # 4. Backfill quy trình học tập (Workflows)
    try:
        backfill_workflows(qdrant, embedder)
    except Exception as e:
        logger.error("Failed backfilling workflows: %s", e)

    # 5. Backfill RAG chunks cho AI Chatbox
    try:
        run_rag_backfill()
    except Exception as e:
        logger.error("Failed backfilling RAG chunks: %s", e)

    logger.info("=== Backfill Complete! ===")


# Cho phép chạy trực tiếp script backfill từ dòng lệnh
if __name__ == "__main__":
    run_backfill()
