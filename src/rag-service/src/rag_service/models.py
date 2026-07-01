"""
Pydantic schemas dùng chung trong rag-service.
"""
from __future__ import annotations

from datetime import datetime
from enum import Enum
from typing import Any

from pydantic import BaseModel, Field


# ---------------------------------------------------------------------------
# Ingestion
# ---------------------------------------------------------------------------

class IndexRequest(BaseModel):
    """Payload gửi từ DMS Engine webhook sau khi OCR hoàn tất."""
    doc_id: str = Field(..., description="ID tài liệu trong DMS Engine")
    extracted_text: str = Field(..., description="Nội dung văn bản sau OCR")
    doc_type: str | None = Field(None, description="Loại tài liệu (invoice, contract, …)")
    file_name: str | None = Field(None, description="Tên file gốc")
    entities: dict[str, Any] | None = Field(None, description="Metadata trích xuất từ OCR structured")


class IndexResponse(BaseModel):
    doc_id: str
    chunk_count: int
    status: str = "indexed"


class DeleteResponse(BaseModel):
    doc_id: str
    deleted_chunks: int
    status: str = "deleted"


# ---------------------------------------------------------------------------
# Retrieval / QA
# ---------------------------------------------------------------------------

class QARequest(BaseModel):
    question: str = Field(..., min_length=1, max_length=2000, description="Câu hỏi của người dùng")
    top_k: int = Field(5, ge=1, le=20, description="Số chunks trả về từ vector search")
    doc_ids: list[str] | None = Field(None, description="Giới hạn tìm kiếm trong tập doc cụ thể")
    use_hybrid: bool = Field(True, description="Kết hợp FTS keyword search với vector search")
    stream: bool = Field(False, description="Stream câu trả lời token-by-token")


class SourceChunk(BaseModel):
    doc_id: str
    chunk_index: int
    text: str
    score: float = Field(..., description="Điểm similarity (0–1)")
    doc_type: str | None = None
    file_name: str | None = None
    entities: dict[str, Any] | None = None


class QAResponse(BaseModel):
    answer: str
    sources: list[SourceChunk]
    model: str
    question: str
    elapsed_ms: int


# ---------------------------------------------------------------------------
# Stats / Health
# ---------------------------------------------------------------------------

class CollectionStats(BaseModel):
    total_chunks: int
    total_documents: int
    embedding_model: str
    collection_name: str


class HealthResponse(BaseModel):
    status: str
    version: str
    embedding_model: str
    collection_stats: CollectionStats | None = None
