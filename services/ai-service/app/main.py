import logging
from contextlib import asynccontextmanager
from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware
from app.core.config import settings
from app.api.routes import health, search
from app.vector_db.qdrant_client import get_qdrant_service
from app.engine.embedder import get_embedder

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(name)s: %(message)s",
)
logger = logging.getLogger("ai_service")


@asynccontextmanager
async def lifespan(app: FastAPI):
    logger.info("Starting FHub AI Semantic Search Service...")
    logger.info("Target Qdrant: %s", settings.QDRANT_URL)
    logger.info("Embedding Model: %s", settings.EMBEDDING_MODEL_NAME)

    # 1. Initialize Qdrant collection & indexes
    try:
        qdrant = get_qdrant_service()
        qdrant.ensure_collection()
    except Exception as e:
        logger.error("Failed to initialize Qdrant collection: %s", e)

    # 2. Warm up model
    try:
        embedder = get_embedder()
        _ = embedder.embed_query("warm up")
        logger.info("Model warm-up completed successfully.")
    except Exception as e:
        logger.warning("Model warm-up warning (will load on first request): %s", e)

    yield

    logger.info("Shutting down FHub AI Semantic Search Service...")


app = FastAPI(
    title="FHub AI Semantic Search Service",
    description="Vector & Semantic Search Engine for FHub Education Network powered by Qdrant & BAAI/bge-m3",
    version="1.0.0",
    lifespan=lifespan,
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

app.include_router(health.router)
app.include_router(search.router)


if __name__ == "__main__":
    import uvicorn
    uvicorn.run("app.main:app", host=settings.HOST, port=settings.PORT, reload=(settings.ENV == "development"))
