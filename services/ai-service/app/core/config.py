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
    QDRANT_TIMEOUT: float = 30.0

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

    # Cấu hình kết nối PostgreSQL IAM Master (phục vụ backfill dữ liệu ban đầu)
    DB_IAM_MASTER_HOST: str = "10.10.10.53"
    DB_IAM_MASTER_PORT: int = 5432
    DB_IAM_MASTER_USER: str = ""
    DB_IAM_MASTER_PASSWORD: str = ""
    DB_IAM_MASTER_NAME: str = "postgres"

    # Cấu hình kết nối PostgreSQL High Throughput (phục vụ backfill hồ sơ & người dùng)
    DB_HIGH_THROUGHPUT_HOST: str = "10.10.10.51"
    DB_HIGH_THROUGHPUT_PORT: int = 5432
    DB_HIGH_THROUGHPUT_USER: str = ""
    DB_HIGH_THROUGHPUT_PASSWORD: str = ""
    DB_HIGH_THROUGHPUT_NAME: str = "postgres"

    # Cấu hình nạp file .env và bỏ qua các biến môi trường không khai báo
    model_config = SettingsConfigDict(
        env_file=(".env", "../.env", "../../.env"),
        env_file_encoding="utf-8",
        extra="ignore"
    )


# Instance cấu hình dùng chung toàn ứng dụng
settings = Settings()
