import os
from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    ENV: str = "production"
    PORT: int = 8000
    HOST: str = "0.0.0.0"

    # Qdrant Vector DB Settings (Read strictly from Environment Variables or Secrets)
    QDRANT_URL: str = ""
    QDRANT_API_KEY: str = ""
    QDRANT_COLLECTION: str = "fhub_knowledge_base"
    QDRANT_TIMEOUT: float = 30.0

    # Model Settings (Self-hosted Multilingual E5 Large - 1024 dims)
    EMBEDDING_MODEL_NAME: str = "intfloat/multilingual-e5-large"
    EMBEDDING_DIMENSION: int = 1024

    # Kafka Event Bus Settings
    KAFKA_BOOTSTRAP_SERVERS: str = "kafka.backend.svc.cluster.local:9092"
    KAFKA_GROUP_ID: str = "fhub-ai-indexing-group"
    KAFKA_TOPICS: list[str] = [
        "fhub.content-service.events.v2",
        "fhub.taxonomy-service.events.v2",
        "fhub.profile-service.events.v2",
        "fhub.identity-service.events.v2",
    ]

    # Database connections (for initial backfill & hydration)
    DB_IAM_MASTER_HOST: str = "10.10.10.53"
    DB_IAM_MASTER_PORT: int = 5432
    DB_IAM_MASTER_USER: str = "postgres"
    DB_IAM_MASTER_PASSWORD: str = "postgres"
    DB_IAM_MASTER_NAME: str = "postgres"

    DB_HIGH_THROUGHPUT_HOST: str = "10.10.10.51"
    DB_HIGH_THROUGHPUT_PORT: int = 5432
    DB_HIGH_THROUGHPUT_USER: str = "postgres"
    DB_HIGH_THROUGHPUT_PASSWORD: str = "postgres"
    DB_HIGH_THROUGHPUT_NAME: str = "postgres"

    model_config = SettingsConfigDict(
        env_file=(".env", "../.env", "../../.env"),
        env_file_encoding="utf-8",
        extra="ignore"
    )


settings = Settings()
