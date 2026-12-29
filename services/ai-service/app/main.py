import logging
from contextlib import asynccontextmanager
from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware
from app.core.config import settings
from app.api.routes import health, search, embed, backlink, chat
from app.vector_db.qdrant_client import get_qdrant_service
from app.engine.embedder import get_embedder
from app.engine.backlink_detector import get_backlink_detector

# Cấu hình logging toàn cục cho AI Service
logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(name)s: %(message)s",
)
logger = logging.getLogger("ai_service")


# Vòng đời khởi động và tắt ứng dụng FastAPI
@asynccontextmanager
async def lifespan(app: FastAPI):
    logger.info("Starting FHub AI Semantic Search Service...")
    logger.info("Target Qdrant: %s", settings.QDRANT_URL)
    logger.info("Embedding Model: %s", settings.EMBEDDING_MODEL_NAME)

    # Bước 1: Khởi tạo Qdrant collection (Semantic Search + RAG Chunks) và các Payload index cần thiết
    try:
        qdrant = get_qdrant_service()
        qdrant.ensure_collection()
        qdrant.ensure_rag_collection()
    except Exception as e:
        logger.error("Failed to initialize Qdrant collection: %s", e)
    
    # Bước 2: Warm-up model Embedding trước để giảm độ trễ cho request đầu tiên
    try:
        embedder = get_embedder()
        _ = embedder.embed_query("warm up")
        logger.info("Model warm-up completed successfully.")
    except Exception as e:
        logger.warning("Model warm-up warning (will load on first request): %s", e)

    # Bước 3: Warm up PhoBERT Malicious Backlink Detector
    try:
        detector = get_backlink_detector()
        status = detector.get_status()
        logger.info("Malicious Backlink Detector status: %s", status)
    except Exception as e:
        logger.warning("Backlink detector warm-up warning: %s", e)

    # Bàn giao quyền điều khiển cho FastAPI phục vụ request
    yield

    logger.info("Shutting down FHub AI Semantic Search Service...")


# Khởi tạo ứng dụng FastAPI chính
app = FastAPI(
    title="FHub AI Semantic Search Service",
    description="Vector & Semantic Search Engine for FHub Education Network powered by Qdrant & intfloat/multilingual-e5-large",
    version="1.0.0",
    lifespan=lifespan,
)

# Cấu hình CORS middleware cho phép gọi API từ các nguồn frontend
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Đăng ký các router kiểm tra sức khỏe, tìm kiếm ngữ nghĩa và embedding nội bộ
app.include_router(health.router)
app.include_router(search.router)
app.include_router(search.recommendations_router)
app.include_router(embed.router)
app.include_router(backlink.router)
app.include_router(chat.router)


# Điểm chạy trực tiếp service bằng Uvicorn
if __name__ == "__main__":
    import uvicorn
    uvicorn.run("app.main:app", host=settings.HOST, port=settings.PORT, reload=(settings.ENV == "development"))
