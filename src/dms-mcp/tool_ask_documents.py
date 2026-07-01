"""
tool_ask_documents.py
---------------------
MCP tool mới: ask_documents

Thêm file này vào src/dms-mcp/ rồi import vào server chính (xem hướng dẫn cuối file).

Công dụng:
  - Hỏi đáp nội dung tài liệu bằng ngữ nghĩa (RAG)
  - Tìm theo tên người, cụm từ mơ hồ, câu hỏi tổng hợp
  - Bổ sung cho search_documents (vẫn dùng search_documents cho filter metadata)
"""

from __future__ import annotations

import logging
import os
from typing import Any

import httpx

logger = logging.getLogger(__name__)

RAG_SERVICE_URL = os.getenv("RAG_SERVICE_URL", "http://rag-service:8000")
RAG_TIMEOUT = float(os.getenv("RAG_TIMEOUT", "30"))


# ---------------------------------------------------------------------------
# Helper
# ---------------------------------------------------------------------------

async def _call_rag(question: str, top_k: int, doc_ids: list[str] | None, use_hybrid: bool) -> dict[str, Any]:
    """Gọi POST /qa của rag-service."""
    payload: dict[str, Any] = {
        "question": question,
        "top_k": top_k,
        "use_hybrid": use_hybrid,
        "stream": False,
    }
    if doc_ids:
        payload["doc_ids"] = doc_ids

    async with httpx.AsyncClient(timeout=RAG_TIMEOUT) as client:
        resp = await client.post(f"{RAG_SERVICE_URL}/qa", json=payload)
        resp.raise_for_status()
        return resp.json()


def _format_response(data: dict[str, Any]) -> str:
    """Định dạng kết quả RAG thành text đẹp cho LLM đọc."""
    answer = data.get("answer", "Không có câu trả lời.")
    sources = data.get("sources", [])
    elapsed = data.get("elapsed_ms", 0)

    lines = [answer, ""]

    if sources:
        lines.append("📄 Nguồn tham khảo:")
        seen_docs: set[str] = set()
        for s in sources:
            doc_id  = s.get("doc_id", "")
            name    = s.get("file_name") or doc_id
            dtype   = s.get("doc_type") or ""
            score   = s.get("score", 0.0)
            cidx    = s.get("chunk_index", -1)

            # Chỉ liệt kê mỗi tài liệu 1 lần
            key = doc_id
            if key in seen_docs:
                continue
            seen_docs.add(key)

            label = f"  • {name}"
            if dtype:
                label += f" [{dtype}]"
            label += f" — độ liên quan: {score:.0%}"
            if cidx >= 0:
                label += f" (đoạn {cidx + 1})"
            lines.append(label)

    lines.append(f"\n⏱ {elapsed}ms")
    return "\n".join(lines)


# ---------------------------------------------------------------------------
# Tool definition — tương thích FastMCP @mcp.tool() decorator
# ---------------------------------------------------------------------------

TOOL_NAME        = "ask_documents"
TOOL_DESCRIPTION = """\
Hỏi đáp thông minh trên toàn bộ kho tài liệu bằng AI (RAG).

Dùng tool này khi:
- Câu hỏi về NỘI DUNG tài liệu ("quy định gì", "điều kiện là gì", "tóm tắt")
- Tìm kiếm theo ngữ nghĩa ("ông Hưng ký", "chính sách về X", "văn bản liên quan đến Y")
- Câu hỏi mơ hồ, dùng từ khác với từ ngữ trong tài liệu
- Tổng hợp thông tin từ nhiều tài liệu

KHÔNG dùng khi cần lọc metadata chính xác (số văn bản, ngày, trạng thái)
→ Dùng search_documents thay thế.

Tham số:
- question (bắt buộc): câu hỏi của người dùng, nguyên văn
- top_k (tuỳ chọn): số đoạn văn bản tham chiếu, mặc định 5
- doc_ids (tuỳ chọn): giới hạn tìm trong danh sách doc_id cụ thể
- use_hybrid (tuỳ chọn): kết hợp keyword + semantic search, mặc định true
"""


async def ask_documents(
    question: str,
    top_k: int = 5,
    doc_ids: list[str] | None = None,
    use_hybrid: bool = True,
) -> str:
    """
    Hỏi đáp thông minh trên kho tài liệu (RAG).

    Args:
        question:    Câu hỏi cần trả lời.
        top_k:       Số đoạn tài liệu tham chiếu (1–20), mặc định 5.
        doc_ids:     Giới hạn tìm trong các doc_id này (None = tìm toàn bộ).
        use_hybrid:  Kết hợp FTS keyword + vector semantic search (mặc định True).

    Returns:
        Câu trả lời kèm danh sách nguồn tài liệu.
    """
    if not question or not question.strip():
        return "Vui lòng cung cấp câu hỏi."

    top_k = max(1, min(top_k, 20))

    try:
        data = await _call_rag(
            question=question.strip(),
            top_k=top_k,
            doc_ids=doc_ids,
            use_hybrid=use_hybrid,
        )
        return _format_response(data)

    except httpx.ConnectError:
        logger.error("Không kết nối được rag-service tại %s", RAG_SERVICE_URL)
        return (
            "⚠️ Dịch vụ hỏi đáp tài liệu (RAG) hiện không khả dụng. "
            "Vui lòng thử lại sau hoặc dùng search_documents để tìm kiếm."
        )
    except httpx.TimeoutException:
        logger.error("rag-service timeout sau %.0fs", RAG_TIMEOUT)
        return "⚠️ Hết thời gian chờ khi truy vấn tài liệu. Vui lòng thử câu hỏi ngắn hơn."
    except httpx.HTTPStatusError as exc:
        logger.error("rag-service trả lỗi HTTP %d: %s", exc.response.status_code, exc.response.text)
        return f"⚠️ Lỗi dịch vụ RAG ({exc.response.status_code}). Vui lòng thử lại."
    except Exception as exc:
        logger.exception("ask_documents lỗi không xác định: %s", exc)
        return "⚠️ Đã xảy ra lỗi khi xử lý câu hỏi. Vui lòng thử lại."


# ---------------------------------------------------------------------------
# HƯỚNG DẪN TÍCH HỢP VÀO dms-mcp SERVER
# ---------------------------------------------------------------------------
#
# Trong file server chính của dms-mcp (thường là main.py hoặc server.py),
# thêm 3 dòng sau:
#
#   from tool_ask_documents import ask_documents, TOOL_NAME, TOOL_DESCRIPTION
#
#   # Đăng ký tool với FastMCP
#   mcp.add_tool(ask_documents, name=TOOL_NAME, description=TOOL_DESCRIPTION)
#
# Nếu dms-mcp dùng decorator style (@mcp.tool()):
#
#   from tool_ask_documents import ask_documents as _ask_documents
#
#   @mcp.tool(name="ask_documents", description=TOOL_DESCRIPTION)
#   async def ask_documents_tool(
#       question: str,
#       top_k: int = 5,
#       doc_ids: list[str] | None = None,
#       use_hybrid: bool = True,
#   ) -> str:
#       return await _ask_documents(question, top_k, doc_ids, use_hybrid)
#
# ---------------------------------------------------------------------------
