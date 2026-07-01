"""
Cấu hình rag-service — đọc từ biến môi trường.
"""
from functools import lru_cache

from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    model_config = SettingsConfigDict(env_file=".env", env_file_encoding="utf-8", extra="ignore")

    # Service
    host: str = "0.0.0.0"
    port: int = 8000
    log_level: str = "info"
    version: str = "0.1.0"

    # Embedding
    embedding_model: str = "BAAI/bge-m3"
    embedding_device: str = "cpu"          # "cuda" nếu có GPU
    embedding_batch_size: int = 32

    # ChromaDB
    chroma_persist_dir: str = "/app/data/chroma"
    chroma_collection: str = "dms_documents"

    # Chunking
    chunk_size: int = 500                  # tokens / ký tự
    chunk_overlap: int = 80

    # LLM
    anthropic_api_key: str = ""
    llm_model: str = "claude-sonnet-4-6"
    llm_max_tokens: int = 1024
    llm_temperature: float = 0.2

    # DMS Engine (để gọi FTS5 hybrid search)
    dms_engine_url: str = "http://dms-engine:9090"
    dms_service_token: str = ""

    # Webhook auth (DMS Engine → rag-service)
    webhook_secret: str = ""               # Nếu rỗng → bỏ qua kiểm tra


@lru_cache
def get_settings() -> Settings:
    return Settings()
