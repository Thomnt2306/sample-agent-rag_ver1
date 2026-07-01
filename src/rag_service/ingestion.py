"""
Ingestion pipeline: nhận extracted_text → chunk → embed → lưu ChromaDB.

Được gọi từ:
  1. POST /index  (webhook từ DMS Engine sau OCR)
  2. DELETE /index/{doc_id}  (khi tài liệu bị xoá)
"""
from __future__ import annotations

import logging
import re
import unicodedata
from typing import Any

import chromadb
from chromadb.config import Settings as ChromaSettings
from sentence_transformers import SentenceTransformer

from .config import Settings

logger = logging.getLogger(__name__)


# ---------------------------------------------------------------------------
# Singleton: model + collection — khởi tạo một lần, dùng lại
# ---------------------------------------------------------------------------

_embed_model: SentenceTransformer | None = None
_chroma_collection: chromadb.Collection | None = None


def get_embed_model(settings: Settings) -> SentenceTransformer:
    global _embed_model
    if _embed_model is None:
        logger.info("Loading embedding model: %s …", settings.embedding_model)
        _embed_model = SentenceTransformer(
            settings.embedding_model,
            device=settings.embedding_device,
        )
        logger.info("Embedding model loaded (dim=%d).", _embed_model.get_sentence_embedding_dimension())
    return _embed_model


def get_collection(settings: Settings) -> chromadb.Collection:
    global _chroma_collection
    if _chroma_collection is None:
        client = chromadb.PersistentClient(
            path=settings.chroma_persist_dir,
            settings=ChromaSettings(anonymized_telemetry=False),
        )
        _chroma_collection = client.get_or_create_collection(
            name=settings.chroma_collection,
            metadata={"hnsw:space": "cosine"},   # cosine similarity
        )
        logger.info(
            "ChromaDB collection '%s' ready — %d chunks.",
            settings.chroma_collection,
            _chroma_collection.count(),
        )
    return _chroma_collection


# ---------------------------------------------------------------------------
# Text cleaning
# ---------------------------------------------------------------------------

def _clean_text(text: str) -> str:
    """Chuẩn hoá Unicode, loại ký tự điều khiển, thu gọn khoảng trắng."""
    text = unicodedata.normalize("NFC", text)
    # Loại ký tự điều khiển (trừ newline)
    text = "".join(ch for ch in text if unicodedata.category(ch) != "Cc" or ch == "\n")
    # Thu gọn nhiều dòng trắng liên tiếp
    text = re.sub(r"\n{3,}", "\n\n", text)
    # Thu gọn khoảng trắng trong cùng dòng
    text = re.sub(r"[^\S\n]+", " ", text)
    return text.strip()


# ---------------------------------------------------------------------------
# Chunking — sliding window theo câu / đoạn
# ---------------------------------------------------------------------------

def _split_into_sentences(text: str) -> list[str]:
    """Tách văn bản thành câu đơn giản, giữ dấu kết thúc câu."""
    # Tách theo dấu câu hoặc xuống dòng đôi (đoạn văn)
    parts = re.split(r"(?<=[.!?।])\s+|(?<=\n)\n", text)
    sentences: list[str] = []
    for part in parts:
        part = part.strip()
        if part:
            sentences.append(part)
    return sentences


def chunk_text(
    text: str,
    chunk_size: int = 500,
    chunk_overlap: int = 80,
) -> list[str]:
    """
    Sliding-window chunking theo số ký tự, ranh giới là câu.

    - chunk_size: số ký tự tối đa mỗi chunk
    - chunk_overlap: số ký tự lặp lại giữa 2 chunk liên tiếp
    """
    text = _clean_text(text)
    if not text:
        return []

    sentences = _split_into_sentences(text)
    if not sentences:
        return []

    chunks: list[str] = []
    current_sentences: list[str] = []
    current_len = 0

    for sent in sentences:
        sent_len = len(sent)

        # Nếu một câu đơn lẻ đã vượt chunk_size → cắt cứng
        if sent_len > chunk_size:
            # Flush current buffer trước
            if current_sentences:
                chunks.append(" ".join(current_sentences))
                current_sentences, current_len = [], 0
            # Cắt câu dài thành các đoạn chunk_size
            for start in range(0, sent_len, chunk_size - chunk_overlap):
                piece = sent[start : start + chunk_size]
                if piece.strip():
                    chunks.append(piece.strip())
            continue

        if current_len + sent_len + 1 > chunk_size and current_sentences:
            chunks.append(" ".join(current_sentences))

            # Giữ lại phần overlap (lấy các câu cuối cho đến khi đủ overlap)
            overlap_sentences: list[str] = []
            overlap_len = 0
            for s in reversed(current_sentences):
                if overlap_len + len(s) + 1 > chunk_overlap:
                    break
                overlap_sentences.insert(0, s)
                overlap_len += len(s) + 1

            current_sentences = overlap_sentences
            current_len = overlap_len

        current_sentences.append(sent)
        current_len += sent_len + 1

    if current_sentences:
        chunks.append(" ".join(current_sentences))

    # Lọc chunk quá ngắn (< 20 ký tự — thường là artifact OCR)
    return [c for c in chunks if len(c) >= 20]


# ---------------------------------------------------------------------------
# Public API
# ---------------------------------------------------------------------------

def index_document(
    doc_id: str,
    extracted_text: str,
    metadata: dict[str, Any],
    settings: Settings,
) -> int:
    """
    Chunk + embed + upsert vào ChromaDB.
    Trả về số chunk đã lưu.
    """
    if not extracted_text or not extracted_text.strip():
        logger.warning("doc_id=%s: extracted_text rỗng, bỏ qua indexing.", doc_id)
        return 0

    chunks = chunk_text(extracted_text, settings.chunk_size, settings.chunk_overlap)
    if not chunks:
        logger.warning("doc_id=%s: không tách được chunk nào.", doc_id)
        return 0

    logger.info("doc_id=%s: %d chunks, bắt đầu embedding …", doc_id, len(chunks))

    model = get_embed_model(settings)
    collection = get_collection(settings)

    # Xoá index cũ (nếu re-index)
    _delete_doc_chunks(doc_id, collection)

    embeddings = model.encode(
        chunks,
        batch_size=settings.embedding_batch_size,
        show_progress_bar=False,
        normalize_embeddings=True,  # cosine similarity → đã chuẩn hoá
    ).tolist()

    ids = [f"{doc_id}__{i}" for i in range(len(chunks))]

    # Mỗi chunk kế thừa metadata của document + thêm chunk_index
    chunk_metadatas = [
        {**metadata, "doc_id": doc_id, "chunk_index": i}
        for i in range(len(chunks))
    ]

    collection.upsert(
        ids=ids,
        documents=chunks,
        embeddings=embeddings,
        metadatas=chunk_metadatas,
    )

    logger.info("doc_id=%s: đã upsert %d chunks vào ChromaDB.", doc_id, len(chunks))
    return len(chunks)


def delete_document(doc_id: str, settings: Settings) -> int:
    """Xoá toàn bộ chunk của doc_id khỏi ChromaDB."""
    collection = get_collection(settings)
    return _delete_doc_chunks(doc_id, collection)


def _delete_doc_chunks(doc_id: str, collection: chromadb.Collection) -> int:
    """Xoá chunk theo doc_id, trả về số chunk bị xoá."""
    results = collection.get(where={"doc_id": doc_id})
    ids_to_delete = results.get("ids", [])
    if ids_to_delete:
        collection.delete(ids=ids_to_delete)
        logger.info("doc_id=%s: đã xoá %d chunks.", doc_id, len(ids_to_delete))
    return len(ids_to_delete)


def get_collection_stats(settings: Settings) -> dict[str, Any]:
    collection = get_collection(settings)
    count = collection.count()

    # Đếm số document duy nhất
    if count > 0:
        all_meta = collection.get(include=["metadatas"])["metadatas"] or []
        doc_ids = {m.get("doc_id") for m in all_meta if m}
    else:
        doc_ids = set()

    return {
        "total_chunks": count,
        "total_documents": len(doc_ids),
        "embedding_model": settings.embedding_model,
        "collection_name": settings.chroma_collection,
    }
