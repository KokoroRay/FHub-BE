from fastapi import APIRouter
from app.core.config import settings
from app.vector_db.qdrant_client import get_qdrant_service
from app.engine.backlink_detector import get_backlink_detector

# Router cho các endpoint kiểm tra trạng thái hoạt động của service
router = APIRouter(prefix="", tags=["Health"])


# Endpoint health check kiểm tra kết nối Qdrant và thông tin model Embedding
@router.get("/health")
@router.get("/api/ai/health")
async def health_check():
    # Kiểm tra khả năng kết nối tới Qdrant bằng cách lấy danh sách collection
    qdrant_status = "connected"
    try:
        qdrant = get_qdrant_service()
        qdrant.client.get_collections()
    except Exception as e:
        qdrant_status = f"unhealthy: {str(e)}"

    backlink_status = get_backlink_detector().get_status()

    # Trả về trạng thái tổng thể (healthy/degraded) cùng cấu hình hiện tại
    return {
        "status": "healthy" if "unhealthy" not in qdrant_status else "degraded",
        "service": "ai-semantic-search-and-backlink-moderation",
        "model": settings.EMBEDDING_MODEL_NAME,
        "dimension": settings.EMBEDDING_DIMENSION,
        "qdrant": qdrant_status,
        "collection": settings.QDRANT_COLLECTION,
        "backlink_model": backlink_status,
    }
