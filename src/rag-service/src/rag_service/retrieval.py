"""
Retrieval pipeline:
  1. Embed câu hỏi
  2. Vector search (ChromaDB)  +  optional FTS5 keyword search (DMS Engine)
  3. Rerank / merge kết quả
  4. Gọi Claude API với context
  5. Trả về answer + sources
"""
from __future__ import annotations

import asyncio
import logging
import time
from typing import Any, AsyncIterator

import httpx
from anthropic import AsyncAnthropic

from .config import Settings
from .ingestion import get_collection, get_embed_model
from .models import QARequest, QAResponse, SourceChunk

logger = logging.getLogger(__name__)

# ---------------------------------------------------------------------------
# System prompt
# ---------------------------------------------------------------------------

SYSTEM_PROMPT = """Bạn là trợ lý hỏi đáp thông minh chuyên về tài liệu hành chính và văn bản doanh nghiệp tiếng Việt.

Nguyên tắc trả lời:
1. Chỉ dựa vào CONTEXT được cung cấp để trả lời. Không suy đoán ngoài context.
2. Nếu context không có đủ thông tin, trả lời thành thật: "Tôi không tìm thấy thông tin này trong tài liệu."
3. Trích dẫn số văn bản, ngày tháng, cơ quan ban hành khi có thể.
4. Trả lời súc tích, rõ ràng, dùng tiếng Việt chuẩn.
5. Nếu câu hỏi liên quan nhiều tài liệu, tổng hợp và ghi rõ nguồn.
"""


# ---------------------------------------------------------------------------
# Vector search
# ---------------------------------------------------------------------------

def _vector_search(
    question: str,
    top_k: int,
    doc_ids: list[str] | None,
    settings: Settings,
) -> list[dict[str, Any]]:
    """Tìm kiếm vector similarity trong ChromaDB."""
    model = get_embed_model(settings)
    collection = get_collection(settings)

    query_vec = model.encode(
        [question],
        normalize_embeddings=True,
        show_progress_bar=False,
    ).tolist()

    where_filter: dict[str, Any] | None = None
    if doc_ids:
        if len(doc_ids) == 1:
            where_filter = {"doc_id": doc_ids[0]}
        else:
            where_filter = {"doc_id": {"$in": doc_ids}}

    results = collection.query(
        query_embeddings=query_vec,
        n_results=min(top_k * 2, collection.count() or 1),  # lấy dư để rerank
        where=where_filter,
        include=["documents", "metadatas", "distances"],
    )

    chunks = []
    docs = results.get("documents", [[]])[0]
    metas = results.get("metadatas", [[]])[0]
    dists = results.get("distances", [[]])[0]

    for doc, meta, dist in zip(docs, metas, dists):
        # ChromaDB cosine distance ∈ [0, 2]; chuyển thành similarity ∈ [0, 1]
        similarity = max(0.0, 1.0 - dist / 2.0)
        chunks.append({
            "text": doc,
            "score": similarity,
            "source": "vector",
            **(meta or {}),
        })

    return chunks


# ---------------------------------------------------------------------------
# FTS5 keyword search (gọi DMS Engine)
# ---------------------------------------------------------------------------

async def _fts_search(
    question: str,
    top_k: int,
    settings: Settings,
) -> list[dict[str, Any]]:
    """Gọi DMS Engine /api/documents/search để lấy kết quả full-text search."""
    if not settings.dms_engine_url:
        return []

    headers: dict[str, str] = {}
    if settings.dms_service_token:
        headers["Authorization"] = f"Bearer {settings.dms_service_token}"

    try:
        async with httpx.AsyncClient(timeout=5.0) as client:
            resp = await client.get(
                f"{settings.dms_engine_url}/api/documents/search",
                params={"q": question, "limit": top_k},
                headers=headers,
            )
            resp.raise_for_status()
            items = resp.json()
    except Exception as exc:
        logger.warning("FTS search thất bại: %s", exc)
        return []

    chunks = []
    for item in items:
        doc_id = item.get("id", "")
        text = item.get("extracted_text") or item.get("summarized_text") or ""
        if not text:
            continue
        # Giả sử FTS score chuẩn hoá: dms không trả score → gán cố định 0.6
        score = float(item.get("fts_score", 0.6))
        chunks.append({
            "doc_id": doc_id,
            "text": text[:1000],   # cắt bớt nếu quá dài
            "score": score,
            "source": "fts",
            "doc_type": item.get("doc_type"),
            "file_name": item.get("file_name"),
            "entities": item.get("entities"),
            "chunk_index": -1,     # FTS không có chunk_index
        })

    return chunks


# ---------------------------------------------------------------------------
# Hybrid merge + dedup
# ---------------------------------------------------------------------------

def _merge_results(
    vector_chunks: list[dict],
    fts_chunks: list[dict],
    top_k: int,
) -> list[dict]:
    """
    Reciprocal Rank Fusion (RRF) đơn giản:
      score_rrf = 1/(k + rank_vector) + 1/(k + rank_fts)
    Sau đó chọn top_k và dedup theo nội dung.
    """
    K = 60  # RRF constant

    # Tạo bảng tra rank
    vec_rank = {c["text"]: i + 1 for i, c in enumerate(vector_chunks)}
    fts_rank = {c["text"]: i + 1 for i, c in enumerate(fts_chunks)}

    # Gom tất cả unique text
    all_texts: dict[str, dict] = {}
    for chunk in vector_chunks + fts_chunks:
        t = chunk["text"]
        if t not in all_texts:
            all_texts[t] = chunk

    # Tính RRF score
    scored = []
    for text, chunk in all_texts.items():
        rrf = 0.0
        if text in vec_rank:
            rrf += 1.0 / (K + vec_rank[text])
        if text in fts_rank:
            rrf += 1.0 / (K + fts_rank[text])
        scored.append({**chunk, "score": rrf})

    scored.sort(key=lambda x: x["score"], reverse=True)
    return scored[:top_k]


# ---------------------------------------------------------------------------
# Build prompt
# ---------------------------------------------------------------------------

def _build_prompt(question: str, chunks: list[dict]) -> str:
    context_parts = []
    for i, chunk in enumerate(chunks, 1):
        doc_id = chunk.get("doc_id", "?")
        file_name = chunk.get("file_name") or doc_id
        doc_type = chunk.get("doc_type") or ""
        header = f"[{i}] Nguồn: {file_name}"
        if doc_type:
            header += f" ({doc_type})"
        context_parts.append(f"{header}\n{chunk['text']}")

    context = "\n\n---\n\n".join(context_parts)

    return f"""CONTEXT từ {len(chunks)} đoạn tài liệu:

{context}

---

Câu hỏi: {question}

Hãy trả lời dựa vào CONTEXT trên. Khi trích dẫn, ghi rõ số thứ tự nguồn [1], [2], …"""


# ---------------------------------------------------------------------------
# Public API
# ---------------------------------------------------------------------------

async def answer_question(
    request: QARequest,
    settings: Settings,
) -> QAResponse:
    """Thực hiện toàn bộ RAG pipeline và trả về QAResponse."""
    start = time.monotonic()

    # 1. Vector search (đồng bộ, chạy trong thread pool)
    loop = asyncio.get_event_loop()
    vector_chunks = await loop.run_in_executor(
        None,
        _vector_search,
        request.question,
        request.top_k,
        request.doc_ids,
        settings,
    )

    # 2. FTS hybrid search (tuỳ chọn)
    if request.use_hybrid:
        fts_chunks = await _fts_search(request.question, request.top_k, settings)
    else:
        fts_chunks = []

    # 3. Merge
    if fts_chunks:
        merged = _merge_results(vector_chunks, fts_chunks, request.top_k)
    else:
        merged = vector_chunks[: request.top_k]

    if not merged:
        elapsed = int((time.monotonic() - start) * 1000)
        return QAResponse(
            answer="Tôi không tìm thấy thông tin liên quan trong tài liệu.",
            sources=[],
            model=settings.llm_model,
            question=request.question,
            elapsed_ms=elapsed,
        )

    # 4. Gọi Claude
    prompt = _build_prompt(request.question, merged)

    client = AsyncAnthropic(api_key=settings.anthropic_api_key)
    response = await client.messages.create(
        model=settings.llm_model,
        max_tokens=settings.llm_max_tokens,
        temperature=settings.llm_temperature,
        system=SYSTEM_PROMPT,
        messages=[{"role": "user", "content": prompt}],
    )
    answer_text = response.content[0].text

    # 5. Build sources
    sources = [
        SourceChunk(
            doc_id=c.get("doc_id", ""),
            chunk_index=c.get("chunk_index", -1),
            text=c["text"],
            score=round(c["score"], 4),
            doc_type=c.get("doc_type"),
            file_name=c.get("file_name"),
            entities=c.get("entities"),
        )
        for c in merged
    ]

    elapsed = int((time.monotonic() - start) * 1000)
    return QAResponse(
        answer=answer_text,
        sources=sources,
        model=settings.llm_model,
        question=request.question,
        elapsed_ms=elapsed,
    )


async def answer_question_stream(
    request: QARequest,
    settings: Settings,
) -> AsyncIterator[str]:
    """
    Streaming version — yield từng token text dưới dạng SSE data line.
    Caller chịu trách nhiệm bọc trong StreamingResponse.
    """
    loop = asyncio.get_event_loop()
    vector_chunks = await loop.run_in_executor(
        None,
        _vector_search,
        request.question,
        request.top_k,
        request.doc_ids,
        settings,
    )

    fts_chunks = await _fts_search(request.question, request.top_k, settings) if request.use_hybrid else []
    merged = _merge_results(vector_chunks, fts_chunks, request.top_k) if fts_chunks else vector_chunks[: request.top_k]

    if not merged:
        yield "data: Tôi không tìm thấy thông tin liên quan trong tài liệu.\n\n"
        yield "data: [DONE]\n\n"
        return

    prompt = _build_prompt(request.question, merged)
    client = AsyncAnthropic(api_key=settings.anthropic_api_key)

    async with client.messages.stream(
        model=settings.llm_model,
        max_tokens=settings.llm_max_tokens,
        temperature=settings.llm_temperature,
        system=SYSTEM_PROMPT,
        messages=[{"role": "user", "content": prompt}],
    ) as stream:
        async for text in stream.text_stream:
            # Escape newline cho SSE
            escaped = text.replace("\n", "\\n")
            yield f"data: {escaped}\n\n"

    yield "data: [DONE]\n\n"
