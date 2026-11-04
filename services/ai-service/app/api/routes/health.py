from fastapi import APIRouter
from app.core.config import settings
from app.vector_db.qdrant_client import get_qdrant_service

router = APIRouter(prefix="", tags=["Health"])


@router.get("/health")
@router.get("/api/ai/health")
async def health_check():
    qdrant_status = "connected"
    try:
        qdrant = get_qdrant_service()
        qdrant.client.get_collections()
    except Exception as e:
        qdrant_status = f"unhealthy: {str(e)}"

    return {
        "status": "healthy" if "unhealthy" not in qdrant_status else "degraded",
        "service": "ai-semantic-search",
        "model": settings.EMBEDDING_MODEL_NAME,
        "dimension": settings.EMBEDDING_DIMENSION,
        "qdrant": qdrant_status,
        "collection": settings.QDRANT_COLLECTION,
    }
