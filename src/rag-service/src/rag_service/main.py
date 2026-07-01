"""
rag-service — FastAPI application
Endpoints:
  GET  /health
  POST /index           — DMS Engine webhook: index tài liệu mới
  DELETE /index/{id}    — Xoá tài liệu khỏi vector DB
  POST /qa              — Hỏi đáp thông minh (JSON + stream)
  GET  /stats           — Thống kê collection
"""
from __future__ import annotations

import hashlib
import hmac
import logging
import os

import uvicorn
from fastapi import BackgroundTasks, Depends, FastAPI, HTTPException, Request, status
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import StreamingResponse

from .config import Settings, get_settings
from .ingestion import delete_document, get_collection_stats, index_document
from .models import (
    CollectionStats,
    DeleteResponse,
    HealthResponse,
    IndexRequest,
    IndexResponse,
    QARequest,
    QAResponse,
)
from .retrieval import answer_question, answer_question_stream

# ---------------------------------------------------------------------------
# Logging
# ---------------------------------------------------------------------------

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s | %(levelname)-8s | %(name)s | %(message)s",
)
logger = logging.getLogger(__name__)

# ---------------------------------------------------------------------------
# App
# ---------------------------------------------------------------------------

app = FastAPI(
    title="RAG Service",
    description="Retrieval-Augmented Generation service cho DMS Engine",
    version="0.1.0",
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["*"],
    allow_headers=["*"],
)


# ---------------------------------------------------------------------------
# Webhook signature verification (tuỳ chọn)
# ---------------------------------------------------------------------------

async def verify_webhook_signature(request: Request, settings: Settings = Depends(get_settings)):
    """
    Kiểm tra HMAC-SHA256 signature từ header X-Webhook-Signature.
    Bỏ qua nếu WEBHOOK_SECRET chưa cấu hình.
    """
    if not settings.webhook_secret:
        return  # Dev mode — không cần xác thực

    sig_header = request.headers.get("X-Webhook-Signature", "")
    if not sig_header:
        raise HTTPException(status_code=status.HTTP_401_UNAUTHORIZED, detail="Missing webhook signature")

    body = await request.body()
    expected = hmac.new(
        settings.webhook_secret.encode(),
        body,
        hashlib.sha256,
    ).hexdigest()

    if not hmac.compare_digest(sig_header, f"sha256={expected}"):
        raise HTTPException(status_code=status.HTTP_403_FORBIDDEN, detail="Invalid webhook signature")


# ---------------------------------------------------------------------------
# Endpoints
# ---------------------------------------------------------------------------

@app.get("/health", response_model=HealthResponse, tags=["system"])
async def health(settings: Settings = Depends(get_settings)):
    """Kiểm tra trạng thái service."""
    try:
        stats = get_collection_stats(settings)
        coll_stats = CollectionStats(**stats)
    except Exception:
        coll_stats = None

    return HealthResponse(
        status="ok",
        version=settings.version,
        embedding_model=settings.embedding_model,
        collection_stats=coll_stats,
    )


@app.get("/stats", response_model=CollectionStats, tags=["system"])
async def stats(settings: Settings = Depends(get_settings)):
    """Thống kê ChromaDB collection."""
    return CollectionStats(**get_collection_stats(settings))


@app.post(
    "/index",
    response_model=IndexResponse,
    status_code=status.HTTP_202_ACCEPTED,
    tags=["ingestion"],
)
async def index(
    payload: IndexRequest,
    background_tasks: BackgroundTasks,
    settings: Settings = Depends(get_settings),
):
    """
    Nhận webhook từ DMS Engine sau khi OCR hoàn tất.
    Indexing chạy trong background task để không block response.
    """
    metadata = {
        "doc_type": payload.doc_type or "",
        "file_name": payload.file_name or "",
    }
    if payload.entities:
        # Flatten entities thành string để ChromaDB lưu được
        metadata["entities_json"] = str(payload.entities)

    def _do_index():
        try:
            n = index_document(
                doc_id=payload.doc_id,
                extracted_text=payload.extracted_text,
                metadata=metadata,
                settings=settings,
            )
            logger.info("Background index hoàn tất: doc_id=%s, chunks=%d", payload.doc_id, n)
        except Exception as exc:
            logger.exception("Background index thất bại: doc_id=%s — %s", payload.doc_id, exc)

    background_tasks.add_task(_do_index)

    return IndexResponse(
        doc_id=payload.doc_id,
        chunk_count=0,   # thực tế chunk_count sẽ biết sau khi background task xong
        status="indexing",
    )


@app.post(
    "/index/sync",
    response_model=IndexResponse,
    tags=["ingestion"],
    summary="Index đồng bộ (blocking, dùng để test)",
)
async def index_sync(
    payload: IndexRequest,
    settings: Settings = Depends(get_settings),
):
    """Index ngay lập tức và trả về kết quả (dùng khi cần biết chunk_count)."""
    metadata = {
        "doc_type": payload.doc_type or "",
        "file_name": payload.file_name or "",
    }
    if payload.entities:
        metadata["entities_json"] = str(payload.entities)

    chunk_count = index_document(
        doc_id=payload.doc_id,
        extracted_text=payload.extracted_text,
        metadata=metadata,
        settings=settings,
    )

    return IndexResponse(doc_id=payload.doc_id, chunk_count=chunk_count)


@app.delete(
    "/index/{doc_id}",
    response_model=DeleteResponse,
    tags=["ingestion"],
)
async def delete_index(
    doc_id: str,
    settings: Settings = Depends(get_settings),
):
    """Xoá toàn bộ chunks của một tài liệu khỏi vector DB."""
    deleted = delete_document(doc_id=doc_id, settings=settings)
    return DeleteResponse(doc_id=doc_id, deleted_chunks=deleted)


@app.post("/qa", tags=["retrieval"])
async def qa(
    request: QARequest,
    settings: Settings = Depends(get_settings),
):
    """
    Hỏi đáp thông minh dựa trên tài liệu đã index.

    - `stream=false` (default): trả về QAResponse JSON
    - `stream=true`: trả về Server-Sent Events (SSE)
    """
    if request.stream:
        return StreamingResponse(
            answer_question_stream(request, settings),
            media_type="text/event-stream",
            headers={
                "Cache-Control": "no-cache",
                "X-Accel-Buffering": "no",   # tắt nginx buffering
            },
        )

    result = await answer_question(request, settings)
    return result


# ---------------------------------------------------------------------------
# Startup event — warm up model
# ---------------------------------------------------------------------------

@app.on_event("startup")
async def startup_event():
    settings = get_settings()
    logger.info("rag-service khởi động — warming up embedding model …")
    try:
        from .ingestion import get_collection, get_embed_model
        get_embed_model(settings)
        get_collection(settings)
        logger.info("Warm-up hoàn tất.")
    except Exception as exc:
        logger.warning("Warm-up thất bại (sẽ thử lại lần đầu gọi): %s", exc)


# ---------------------------------------------------------------------------
# Entry point
# ---------------------------------------------------------------------------

if __name__ == "__main__":
    settings = get_settings()
    uvicorn.run(
        "rag_service.main:app",
        host=settings.host,
        port=settings.port,
        log_level=settings.log_level,
        reload=False,
    )
