import logging
import sys
import psycopg2
from psycopg2.extras import RealDictCursor
from qdrant_client.http import models
from app.core.config import settings
from app.engine.embedder import get_embedder
from app.vector_db.qdrant_client import get_qdrant_service, generate_point_id

# Cấu hình logging cho script backfill dữ liệu ban đầu
logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(name)s: %(message)s",
)
logger = logging.getLogger("ai_service.backfill")


# Mở kết nối PostgreSQL tới DB IAM Master (chứa Content & Taxonomy)
def get_lxc103_connection():
    return psycopg2.connect(
        host=settings.DB_IAM_MASTER_HOST,
        port=settings.DB_IAM_MASTER_PORT,
        user=settings.DB_IAM_MASTER_USER,
        password=settings.DB_IAM_MASTER_PASSWORD,
        dbname=settings.DB_IAM_MASTER_NAME,
        cursor_factory=RealDictCursor,
    )


# Mở kết nối PostgreSQL tới DB High Throughput (chứa Profile & Identity)
def get_lxc101_connection():
    return psycopg2.connect(
        host=settings.DB_HIGH_THROUGHPUT_HOST,
        port=settings.DB_HIGH_THROUGHPUT_PORT,
        user=settings.DB_HIGH_THROUGHPUT_USER,
        password=settings.DB_HIGH_THROUGHPUT_PASSWORD,
        dbname=settings.DB_HIGH_THROUGHPUT_NAME,
        cursor_factory=RealDictCursor,
    )


# Backfill toàn bộ câu hỏi chưa bị xóa từ Content.Questions lên Qdrant
def backfill_questions(qdrant, embedder):
    logger.info("--- Backfilling Questions from Content.Questions ---")
    # Bước 1: Đọc danh sách câu hỏi hợp lệ từ PostgreSQL
    conn = get_lxc103_connection()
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


# Backfill hồ sơ người dùng công khai từ Profile.UserProfiles kết hợp Identity.Users
def backfill_users(qdrant, embedder):
    logger.info("--- Backfilling Users from Profile.UserProfiles & Identity.Users ---")
    # Bước 1: Truy vấn hồ sơ công khai kèm mã sinh viên, email và trạng thái tài khoản
    conn = get_lxc101_connection()
    try:
        with conn.cursor() as cur:
            cur.execute("""
                SELECT p."UserId", p."FullName", p."DisplayName", p."Bio", p."AvatarUrl",
                       p."CampusId", p."MajorId", p."ProfileVisibility",
                       u."StudentCode", u."Email", u."AccountStatus"
                FROM "Profile"."UserProfiles" p
                LEFT JOIN "Identity"."Users" u ON p."UserId" = u."UserId"
                WHERE p."DeletedAt" IS NULL AND (p."ProfileVisibility" = 'PUBLIC' OR p."ProfileVisibility" IS NULL)
            """)
            users = cur.fetchall()
    finally:
        conn.close()

    logger.info("Found %d public user profiles.", len(users))
    if not users:
        return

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


# Backfill toàn bộ danh mục môn học từ Taxonomy.Course theo từng batch
def backfill_courses(qdrant, embedder):
    logger.info("--- Backfilling Courses from Taxonomy.Course ---")
    # Bước 1: Đọc toàn bộ danh sách môn học từ PostgreSQL
    conn = get_lxc103_connection()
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


# Backfill quy trình học tập từ Content.Workflows lên Qdrant
def backfill_workflows(qdrant, embedder):
    logger.info("--- Backfilling Workflows from Content.Workflows ---")
    conn = get_lxc103_connection()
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


# Hàm điều phối quá trình backfill toàn bộ dữ liệu ban đầu vào Qdrant
def run_backfill():
    logger.info("=== Starting Initial Data Backfill to Qdrant ===")
    qdrant = get_qdrant_service()
    qdrant.ensure_collection()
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

    logger.info("=== Backfill Complete! ===")


# Cho phép chạy trực tiếp script backfill từ dòng lệnh
if __name__ == "__main__":
    run_backfill()
