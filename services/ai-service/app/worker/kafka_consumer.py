import asyncio
import json
import logging
import time
from typing import Any, Dict, List
import httpx
from aiokafka import AIOKafkaConsumer
from app.core.config import settings
from app.engine.chunker import chunk_text
from app.engine.embedder import get_embedder
from app.vector_db.qdrant_client import get_qdrant_service

# Cấu hình logging cho Kafka Worker đồng bộ dữ liệu sang Qdrant
logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(name)s: %(message)s",
)
logger = logging.getLogger("ai_service.worker")


# Client gọi HTTP nội bộ sang ai-nlp-svc (/internal/embed) giúp worker không cần load bản copy model 2.2GB
class RemoteEmbedderClient:
    def __init__(self, base_url: str, timeout: float = 30.0, max_retries: int = 3):
        self.endpoint = f"{base_url.rstrip('/')}/internal/embed"
        self.timeout = timeout
        self.max_retries = max_retries
        self._client = httpx.Client(timeout=timeout)

    def embed_query(self, query: str) -> List[float]:
        return self._embed(query, mode="query")

    def embed_document(self, text: str) -> List[float]:
        return self._embed(text, mode="document")

    def _embed(self, text: str, mode: str) -> List[float]:
        cleaned = (text or "").strip()
        if not cleaned:
            return [0.0] * settings.EMBEDDING_DIMENSION

        last_err: Exception | None = None
        for attempt in range(1, self.max_retries + 1):
            try:
                resp = self._client.post(
                    self.endpoint,
                    json={"text": cleaned, "mode": mode},
                )
                resp.raise_for_status()
                return resp.json()["vector"]
            except Exception as exc:
                last_err = exc
                wait_sec = min(2 ** attempt, 10)
                logger.warning(
                    "Remote embed call failed (attempt %d/%d): %s. Retrying in %ds...",
                    attempt,
                    self.max_retries,
                    exc,
                    wait_sec,
                )
                time.sleep(wait_sec)

        raise RuntimeError(f"Remote embedding failed after {self.max_retries} retries: {last_err}")

    def close(self) -> None:
        self._client.close()


def _embed_passage(embedder, text: str) -> List[float]:
    if hasattr(embedder, "embed_document"):
        return embedder.embed_document(text)
    if hasattr(embedder, "embed_documents"):
        return embedder.embed_documents([text])[0]
    return embedder.embed_query(text)


def _embed_passages(embedder, texts: List[str]) -> List[List[float]]:
    if not texts:
        return []
    if hasattr(embedder, "embed_documents"):
        return embedder.embed_documents(texts)
    return [_embed_passage(embedder, t) for t in texts]


def _sync_rag_chunks(
    qdrant,
    embedder,
    entity_type: str,
    entity_id: Any,
    header: str,
    body: str,
    base_payload: Dict[str, Any],
):
    """Chunk hóa toàn văn tài liệu và đồng bộ vào collection RAG (không làm gián đoạn semantic search nếu lỗi)."""
    if not hasattr(qdrant, "upsert_rag_chunks"):
        return
    try:
        chunks = chunk_text(
            body,
            header=header,
            chunk_size=settings.RAG_CHUNK_SIZE,
            chunk_overlap=settings.RAG_CHUNK_OVERLAP,
        )
        if not chunks:
            return
        vectors = _embed_passages(embedder, chunks)
        qdrant.upsert_rag_chunks(
            entity_type=entity_type,
            entity_id=entity_id,
            chunks=chunks,
            vectors=vectors,
            base_payload=base_payload,
        )
    except Exception as exc:
        logger.warning("RAG chunk sync warning for %s:%s: %s", entity_type, entity_id, exc)


def _delete_rag_entity(qdrant, entity_type: str, entity_id: Any):
    if hasattr(qdrant, "delete_rag_entity"):
        qdrant.delete_rag_entity(entity_type, entity_id)


# Xử lý từng sự kiện CDC từ Kafka để cập nhật hoặc xóa Vector tương ứng trên Qdrant
async def process_event(event: Dict[str, Any], embedder, qdrant):
    # Trích xuất thông tin định danh bản ghi và dữ liệu Payload từ event
    schema = event.get("schema", "")
    table = event.get("table", "")
    key = str(event.get("key", ""))
    is_deleted = event.get("deleted", False)
    data = event.get("data", {}) or {}

    if not key:
        return

    # Kiểm tra xóa cứng hoặc xóa mềm (DeletedAt) để gỡ bỏ thực thể khỏi Qdrant
    if is_deleted or data.get("DeletedAt") is not None:
        if table == "Articles":
            qdrant.delete_entity("ARTICLE", key)
            _delete_rag_entity(qdrant, "ARTICLE", key)
        elif table == "Questions":
            qdrant.delete_entity("QUESTION", key)
            _delete_rag_entity(qdrant, "QUESTION", key)
        elif table == "StudyMaterials":
            qdrant.delete_entity("STUDY_MATERIAL", key)
            _delete_rag_entity(qdrant, "STUDY_MATERIAL", key)
        elif table == "Workflows":
            qdrant.delete_entity("WORKFLOW", key)
            _delete_rag_entity(qdrant, "WORKFLOW", key)
        elif table == "Course":
            qdrant.delete_entity("COURSE", key)
            _delete_rag_entity(qdrant, "COURSE", key)
        elif table == "UserProfiles":
            user_id = data.get("UserId") or data.get("userId") or key
            qdrant.delete_entity("USER", user_id)
        logger.info("Deleted entity %s:%s from Qdrant", table, key)
        return

    # 1. Đồng bộ bảng Articles (chỉ lập chỉ mục bài viết đã PUBLISHED, ngược lại xóa)
    if table == "Articles":
        status = data.get("Status", "DRAFT")
        if status == "PUBLISHED":
            title = data.get("Title", "")
            summary = data.get("Summary", "") or ""
            content = data.get("Content", "") or ""
            text_to_embed = f"Bài viết: {title}\n{summary}\n{content[:1500]}"
            vector = _embed_passage(embedder, text_to_embed)
            payload = {
                "title": title,
                "summary": summary,
                "content_snippet": (summary or content)[:200],
                "author_user_id": data.get("AuthorUserId"),
                "status": "PUBLISHED",
                "created_at": data.get("CreatedAt"),
            }
            qdrant.upsert_entity(
                entity_type="ARTICLE",
                entity_id=key,
                vector=vector,
                payload=payload,
            )
            _sync_rag_chunks(
                qdrant,
                embedder,
                entity_type="ARTICLE",
                entity_id=key,
                header=f"Bài viết: {title}",
                body=f"{summary}\n\n{content}",
                base_payload=payload,
            )
            logger.info("Indexed Article %s: %s", key, title[:30])
        else:
            qdrant.delete_entity("ARTICLE", key)
            _delete_rag_entity(qdrant, "ARTICLE", key)

    # 2. Đồng bộ bảng Questions (chỉ lập chỉ mục câu hỏi OPEN hoặc RESOLVED)
    elif table == "Questions":
        status = data.get("Status", "OPEN")
        if status in ["OPEN", "RESOLVED"]:
            title = data.get("Title", "")
            body = data.get("Body", "") or ""
            course_id = data.get("CourseId")
            text_to_embed = f"Câu hỏi: {title}\n{body[:1500]}"
            vector = _embed_passage(embedder, text_to_embed)
            payload = {
                "title": title,
                "content_snippet": body[:200],
                "course_id": int(course_id) if course_id else None,
                "author_user_id": data.get("AuthorUserId"),
                "status": status,
                "created_at": data.get("CreatedAt"),
            }
            qdrant.upsert_entity(
                entity_type="QUESTION",
                entity_id=key,
                vector=vector,
                payload=payload,
            )
            _sync_rag_chunks(
                qdrant,
                embedder,
                entity_type="QUESTION",
                entity_id=key,
                header=f"Câu hỏi thảo luận: {title}",
                body=body,
                base_payload=payload,
            )
            logger.info("Indexed Question %s: %s", key, title[:30])
        else:
            qdrant.delete_entity("QUESTION", key)
            _delete_rag_entity(qdrant, "QUESTION", key)

    # 3. Đồng bộ bảng StudyMaterials (chỉ lập chỉ mục tài liệu đã PUBLISHED)
    elif table == "StudyMaterials":
        status = data.get("Status", "PUBLISHED")
        if status == "PUBLISHED":
            title = data.get("Title", "")
            desc = data.get("Description", "") or ""
            course_id = data.get("CourseId")
            mat_type = data.get("MaterialType", "")
            text_to_embed = f"Tài liệu môn học {mat_type}: {title}\n{desc}"
            vector = _embed_passage(embedder, text_to_embed)
            payload = {
                "title": title,
                "content_snippet": desc[:200],
                "course_id": int(course_id) if course_id else None,
                "material_type": mat_type,
                "status": "PUBLISHED",
                "created_at": data.get("CreatedAt"),
            }
            qdrant.upsert_entity(
                entity_type="STUDY_MATERIAL",
                entity_id=key,
                vector=vector,
                payload=payload,
            )
            _sync_rag_chunks(
                qdrant,
                embedder,
                entity_type="STUDY_MATERIAL",
                entity_id=key,
                header=f"Tài liệu môn học ({mat_type}): {title}",
                body=desc,
                base_payload=payload,
            )
            logger.info("Indexed StudyMaterial %s: %s", key, title[:30])
        else:
            qdrant.delete_entity("STUDY_MATERIAL", key)
            _delete_rag_entity(qdrant, "STUDY_MATERIAL", key)

    # 4. Đồng bộ bảng Course (chỉ lập chỉ mục môn học đang ACTIVE)
    elif table == "Course":
        is_active = data.get("IsActive")
        is_course_active = (is_active is True) if is_active is not None else (data.get("Status") == "ACTIVE")
        if is_course_active:
            code = data.get("CourseCode", "")
            name = data.get("CourseName", "")
            desc = data.get("Description", "") or ""
            campus_id = data.get("CampusId")
            major_id = data.get("MajorId")
            text_to_embed = f"Môn học {code} - {name}\nMô tả: {desc}"
            vector = _embed_passage(embedder, text_to_embed)
            payload = {
                "title": f"{code} - {name}",
                "course_code": code,
                "course_name": name,
                "content_snippet": desc[:200],
                "campus_id": int(campus_id) if campus_id else None,
                "major_id": int(major_id) if major_id else None,
                "status": "ACTIVE",
            }
            qdrant.upsert_entity(
                entity_type="COURSE",
                entity_id=key,
                vector=vector,
                payload=payload,
            )
            _sync_rag_chunks(
                qdrant,
                embedder,
                entity_type="COURSE",
                entity_id=key,
                header=f"Môn học {code} - {name}",
                body=desc or f"Môn học {code} ({name})",
                base_payload=payload,
            )
            logger.info("Indexed Course %s: %s", key, code)
        else:
            qdrant.delete_entity("COURSE", key)
            _delete_rag_entity(qdrant, "COURSE", key)

    # 5. Đồng bộ bảng UserProfiles (chỉ lập chỉ mục hồ sơ PUBLIC — luôn dùng UserId, KHÔNG dùng ProfileId)
    elif table == "UserProfiles":
        user_id = data.get("UserId") or data.get("userId") or key
        visibility = data.get("ProfileVisibility", "PUBLIC")
        if visibility == "PUBLIC":
            full_name = data.get("FullName", "")
            display_name = data.get("DisplayName", "") or ""
            bio = data.get("Bio", "") or ""
            campus_id = data.get("CampusId")
            major_id = data.get("MajorId")
            text_to_embed = f"Sinh viên: {full_name} ({display_name}). Giới thiệu: {bio}"
            vector = _embed_passage(embedder, text_to_embed)
            qdrant.upsert_entity(
                entity_type="USER",
                entity_id=user_id,
                vector=vector,
                payload={
                    "title": full_name or display_name,
                    "full_name": full_name,
                    "display_name": display_name,
                    "content_snippet": bio[:200],
                    "avatar_url": data.get("AvatarUrl"),
                    "campus_id": int(campus_id) if campus_id else None,
                    "major_id": int(major_id) if major_id else None,
                    "status": "ACTIVE",
                },
            )
            logger.info("Indexed User %s: %s", user_id, full_name or display_name)
        else:
            qdrant.delete_entity("USER", user_id)

    # 6. Đồng bộ bảng Workflows (chỉ lập chỉ mục quy trình đã PUBLISHED)
    elif table == "Workflows":
        status = data.get("Status", "DRAFT")
        if status == "PUBLISHED":
            title = data.get("Title", "")
            desc = data.get("Description", "") or ""
            course_id = data.get("CourseId")
            text_to_embed = f"Quy trình học tập: {title}\n{desc[:1500]}"
            vector = _embed_passage(embedder, text_to_embed)
            payload = {
                "title": title,
                "content_snippet": desc[:200],
                "course_id": int(course_id) if course_id else None,
                "author_user_id": data.get("AuthorUserId"),
                "status": "PUBLISHED",
                "created_at": data.get("CreatedAt"),
            }
            qdrant.upsert_entity(
                entity_type="WORKFLOW",
                entity_id=key,
                vector=vector,
                payload=payload,
            )
            _sync_rag_chunks(
                qdrant,
                embedder,
                entity_type="WORKFLOW",
                entity_id=key,
                header=f"Quy trình học tập: {title}",
                body=desc,
                base_payload=payload,
            )
            logger.info("Indexed Workflow %s: %s", key, title[:30])
        else:
            qdrant.delete_entity("WORKFLOW", key)
            _delete_rag_entity(qdrant, "WORKFLOW", key)


# Hàm chính khởi chạy Kafka consumer lắng nghe các topic và đồng bộ vào Qdrant
async def main():
    logger.info("Starting AI Pipeline Kafka Worker...")
    logger.info("Connecting to Kafka: %s", settings.KAFKA_BOOTSTRAP_SERVERS)
    logger.info("Subscribing to topics: %s", settings.KAFKA_TOPICS)

    # Bước 1: Chuẩn bị Qdrant collection (Semantic Search + RAG Chunks) và nạp Embedder
    qdrant = get_qdrant_service()
    qdrant.ensure_collection()
    qdrant.ensure_rag_collection()
    remote_embedder: RemoteEmbedderClient | None = None
    if settings.EMBEDDING_SERVICE_URL.strip():
        logger.info("Using remote embedding service: %s", settings.EMBEDDING_SERVICE_URL)
        remote_embedder = RemoteEmbedderClient(settings.EMBEDDING_SERVICE_URL)
        embedder = remote_embedder
    else:
        embedder = get_embedder()

    # Bước 2: Khởi tạo AIOKafkaConsumer đăng ký các topic sự kiện
    consumer = AIOKafkaConsumer(
        *settings.KAFKA_TOPICS,
        bootstrap_servers=settings.KAFKA_BOOTSTRAP_SERVERS,
        group_id=settings.KAFKA_GROUP_ID,
        auto_offset_reset="latest",
        enable_auto_commit=True,
    )

    # Bước 3: Thử kết nối Kafka với cơ chế exponential backoff (tối đa 10 lần)
    max_retries = 10
    retry_count = 0
    while retry_count < max_retries:
        try:
            await consumer.start()
            logger.info("Kafka consumer connected and listening...")
            break
        except Exception as e:
            retry_count += 1
            wait_time = min(2 ** retry_count, 30)
            logger.warning("Kafka not ready yet (%s). Retrying in %ds...", e, wait_time)
            await asyncio.sleep(wait_time)

    # Bước 4: Đọc và xử lý từng message JSON từ Kafka cho đến khi worker dừng
    try:
        async for msg in consumer:
            try:
                payload = json.loads(msg.value.decode("utf-8"))
                await process_event(payload, embedder, qdrant)
            except Exception as e:
                logger.error("Error processing Kafka message from %s: %s", msg.topic, e)
    finally:
        await consumer.stop()
        if remote_embedder is not None:
            remote_embedder.close()
        logger.info("Kafka consumer stopped.")


# Điểm chạy worker bất đồng bộ bằng asyncio
if __name__ == "__main__":
    asyncio.run(main())
