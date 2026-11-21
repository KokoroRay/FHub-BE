import logging
import sys
import psycopg2
from psycopg2.extras import RealDictCursor
from qdrant_client.http import models
from app.core.config import settings
from app.engine.embedder import get_embedder
from app.vector_db.qdrant_client import get_qdrant_service, generate_point_id

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(name)s: %(message)s",
)
logger = logging.getLogger("ai_service.backfill")


def get_lxc103_connection():
    return psycopg2.connect(
        host=settings.DB_IAM_MASTER_HOST,
        port=settings.DB_IAM_MASTER_PORT,
        user=settings.DB_IAM_MASTER_USER,
        password=settings.DB_IAM_MASTER_PASSWORD,
        dbname=settings.DB_IAM_MASTER_NAME,
        cursor_factory=RealDictCursor,
    )


def get_lxc101_connection():
    return psycopg2.connect(
        host=settings.DB_HIGH_THROUGHPUT_HOST,
        port=settings.DB_HIGH_THROUGHPUT_PORT,
        user=settings.DB_HIGH_THROUGHPUT_USER,
        password=settings.DB_HIGH_THROUGHPUT_PASSWORD,
        dbname=settings.DB_HIGH_THROUGHPUT_NAME,
        cursor_factory=RealDictCursor,
    )


def backfill_questions(qdrant, embedder):
    logger.info("--- Backfilling Questions from Content.Questions ---")
    conn = get_lxc103_connection()
    try:
        with conn.cursor() as cur:
            cur.execute("""
                SELECT "QuestionId", "Title", "Body", "CourseId", "AuthorUserId", "Status", "CreatedAt"
                FROM "Content"."Questions"
                WHERE "DeletedAt" IS NULL
            """)
            questions = cur.fetchall()
    finally:
        conn.close()

    logger.info("Found %d questions.", len(questions))
    if not questions:
        return

    texts = [f"Câu hỏi: {q['Title']}\n{(q['Body'] or '')[:1500]}" for q in questions]
    vectors = embedder.embed_documents(texts)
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


def backfill_users(qdrant, embedder):
    logger.info("--- Backfilling Users from Profile.UserProfiles & Identity.Users ---")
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

    texts = []
    for u in users:
        fname = u["FullName"] or ""
        dname = u["DisplayName"] or ""
        scode = u["StudentCode"] or ""
        email = u.get("Email") or ""
        bio = u["Bio"] or ""
        texts.append(f"Sinh viên: {fname} ({dname}) - Mã SV: {scode} - Email: {email}. Giới thiệu: {bio}")

    vectors = embedder.embed_documents(texts)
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


def backfill_courses(qdrant, embedder):
    logger.info("--- Backfilling Courses from Taxonomy.Course ---")
    conn = get_lxc103_connection()
    try:
        with conn.cursor() as cur:
            cur.execute("""
                SELECT "CourseId", "CourseCode", "CourseName", "Description", "IsActive"
                FROM "Taxonomy"."Course"
            """)
            courses = cur.fetchall()
    finally:
        conn.close()

    logger.info("Found %d courses.", len(courses))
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


def run_backfill():
    logger.info("=== Starting Initial Data Backfill to Qdrant ===")
    qdrant = get_qdrant_service()
    qdrant.ensure_collection()
    embedder = get_embedder()

    # 1. Questions (small & fast)
    try:
        backfill_questions(qdrant, embedder)
    except Exception as e:
        logger.error("Failed backfilling questions: %s", e)

    # 2. Users (small & fast)
    try:
        backfill_users(qdrant, embedder)
    except Exception as e:
        logger.error("Failed backfilling users: %s", e)

    # 3. Courses (large)
    try:
        backfill_courses(qdrant, embedder)
    except Exception as e:
        logger.error("Failed backfilling courses: %s", e)

    logger.info("=== Backfill Complete! ===")


if __name__ == "__main__":
    run_backfill()
