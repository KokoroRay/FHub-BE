import os
from pydantic_settings import BaseSettings, SettingsConfigDict


# Schema cấu hình tập trung cho AI Service (đọc từ biến môi trường và file .env)
class Settings(BaseSettings):
    # Cấu hình môi trường và server FastAPI
    ENV: str = "production"
    PORT: int = 8000
    HOST: str = "0.0.0.0"

    # Cấu hình Qdrant Vector DB (đọc từ biến môi trường hoặc Secret)
    QDRANT_URL: str = ""
    QDRANT_API_KEY: str = ""
    QDRANT_COLLECTION: str = "fhub_knowledge_base"
    QDRANT_RAG_COLLECTION: str = "fhub_rag_chunks"
    QDRANT_TIMEOUT: float = 30.0

    # Cấu hình LLM DeepSeek V4.1-Flash cho AI RAG Chatbox (OpenAI-compatible API; model ID chính thức: deepseek-flash)
    DEEPSEEK_API_KEY: str = ""
    DEEPSEEK_BASE_URL: str = "https://api.deepseek.com"
    DEEPSEEK_MODEL: str = "deepseek-flash"
    DEEPSEEK_TIMEOUT: float = 60.0
    DEEPSEEK_MAX_TOKENS: int = 1500
    DEEPSEEK_TEMPERATURE: float = 0.3

    # Cấu hình tham số RAG (Chunking, Retrieval, Conversation Memory)
    RAG_CHUNK_SIZE: int = 1200
    RAG_CHUNK_OVERLAP: int = 200
    RAG_TOP_K: int = 6
    RAG_SCORE_THRESHOLD: float = 0.25
    RAG_MAX_HISTORY_TURNS: int = 6

    # Cấu hình model Embedding (Multilingual E5 Large tự host - 1024 chiều)
    EMBEDDING_MODEL_NAME: str = "intfloat/multilingual-e5-large"
    EMBEDDING_DIMENSION: int = 1024
    # Khi thiết lập trên ai-pipeline-worker, gọi HTTP nội bộ sang ai-nlp-svc thay vì load bản copy model thứ 2
    EMBEDDING_SERVICE_URL: str = ""

    # Malicious Backlink Detection Model Settings (PhoBERT Base v9 + VnCoreNLP)
    BACKLINK_MODEL_DIR: str = ""
    VNCORENLP_JAR_PATH: str = ""
    BACKLINK_CONFIDENCE_THRESHOLD: float = 0.55
    BACKLINK_SCRAPE_TIMEOUT: float = 6.0

    # Cấu hình Kafka Event Bus để đồng bộ dữ liệu thời gian thực
    KAFKA_BOOTSTRAP_SERVERS: str = "kafka.backend.svc.cluster.local:9092"
    KAFKA_GROUP_ID: str = "fhub-ai-indexing-group"
    KAFKA_TOPICS: list[str] = [
        "fhub.content-service.events.v2",
        "fhub.taxonomy-service.events.v2",
        "fhub.profile-service.events.v2",
        "fhub.identity-service.events.v2",
    ]

    # Cấu hình kết nối PostgreSQL theo kiến trúc 7 Database-per-Service riêng biệt
    # (Phục vụ script backfill offline: Production K8s đi qua pgbouncer-svc:6432 với 4 DB riêng;
    #  Local Docker Compose dùng DB_HOST:5432 với database postgres và phân tách theo schema)
    DB_HOST: str = "host.docker.internal"
    DB_PORT: int = 5432
    DB_USER: str = "postgres"
    DB_PASSWORD: str = ""
    DB_NAME: str = "postgres"

    # Identity DB (identity_db — bảng "Identity"."Users")
    DB_IDENTITY_HOST: str = ""
    DB_IDENTITY_PORT: int = 0
    DB_IDENTITY_USER: str = ""
    DB_IDENTITY_PASSWORD: str = ""
    DB_IDENTITY_NAME: str = "identity_db"

    # Profile DB (profile_db — bảng "Profile"."UserProfiles")
    DB_PROFILE_HOST: str = ""
    DB_PROFILE_PORT: int = 0
    DB_PROFILE_USER: str = ""
    DB_PROFILE_PASSWORD: str = ""
    DB_PROFILE_NAME: str = "profile_db"

    # Taxonomy DB (taxonomy_db — bảng "Taxonomy"."Course")
    DB_TAXONOMY_HOST: str = ""
    DB_TAXONOMY_PORT: int = 0
    DB_TAXONOMY_USER: str = ""
    DB_TAXONOMY_PASSWORD: str = ""
    DB_TAXONOMY_NAME: str = "taxonomy_db"

    # Content DB (content_db — bảng "Content"."Questions", "Content"."Workflows")
    DB_CONTENT_HOST: str = ""
    DB_CONTENT_PORT: int = 0
    DB_CONTENT_USER: str = ""
    DB_CONTENT_PASSWORD: str = ""
    DB_CONTENT_NAME: str = "content_db"

    # Cấu hình nạp file .env và bỏ qua các biến môi trường không khai báo
    model_config = SettingsConfigDict(
        env_file=(".env", "../.env", "../../.env"),
        env_file_encoding="utf-8",
        extra="ignore"
    )


# Instance cấu hình dùng chung toàn ứng dụng
settings = Settings()
