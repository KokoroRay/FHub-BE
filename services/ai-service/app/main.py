import asyncio
import logging
import os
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


async def _idle_model_reaper(idle_seconds: float, check_interval: float = 60.0):
    """Tự động giải phóng các model AI về chế độ ngủ khi không có request sau idle_seconds."""
    while True:
        try:
            await asyncio.sleep(check_interval)
            get_embedder().unload_if_idle(idle_seconds)
            get_backlink_detector().unload_if_idle(idle_seconds)
        except asyncio.CancelledError:
            break
        except Exception as e:
            logger.warning("Idle model reaper warning: %s", e)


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

    warmup_on_startup = os.getenv("AI_WARMUP_ON_STARTUP", "false").strip().lower() in ("1", "true", "yes")
    idle_unload_seconds = float(os.getenv("AI_IDLE_UNLOAD_SECONDS", "600"))

    if warmup_on_startup:
        try:
            embedder = get_embedder()
            _ = embedder.embed_query("warm up")
            logger.info("Model warm-up completed successfully.")
        except Exception as e:
            logger.warning("Model warm-up warning (will load on first request): %s", e)

        try:
            detector = get_backlink_detector()
            status = detector.get_status(wake=True)
            logger.info("Malicious Backlink Detector status: %s", status)
        except Exception as e:
            logger.warning("Backlink detector warm-up warning: %s", e)
    else:
        detector_status = get_backlink_detector().get_status(wake=False)
        logger.info(
            "AI Service started in sleep-ready lazy mode (idle auto-unload=%.0fs). Backlink detector: %s",
            idle_unload_seconds,
            detector_status,
        )

    reaper_task = None
    if idle_unload_seconds > 0:
        reaper_task = asyncio.create_task(_idle_model_reaper(idle_unload_seconds))

    # Bàn giao quyền điều khiển cho FastAPI phục vụ request
    yield

    if reaper_task is not None:
        reaper_task.cancel()
        try:
            await reaper_task
        except asyncio.CancelledError:
            pass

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
