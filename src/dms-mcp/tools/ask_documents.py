"""
tools/ask_documents.py
Tool RAG hỏi đáp thông minh — thêm vào dms-mcp server.

Cách tích hợp:
  1. Copy file này vào src/dms-mcp/tools/ask_documents.py
  2. Import và đăng ký trong main.py của dms-mcp (xem hướng dẫn cuối file)
"""
from __future__ import annotations

import logging
import os
from typing import Annotated

import httpx
from pydantic import Field

logger = logging.getLogger(__name__)

RAG_SERVICE_URL = os.getenv("RAG_SERVICE_URL", "http://rag-service:8000")
RAG_TIMEOUT = float(os.getenv("RAG_TIMEOUT", "30"))


# ---------------------------------------------------------------------------
# Helper
# ---------------------------------------------------------------------------

async def _call_rag_qa(
    question: str,
    top_k: int = 5,
    doc_ids: list[str] | None = None,
    use_hybrid: bool = True,
) -> dict:
    """Gọi POST /qa của rag-service."""
    payload: dict = {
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


def _format_result(data: dict) -> str:
    """
    Format kết quả RAG thành chuỗi văn bản rõ ràng cho LLM agent đọc.
    Bao gồm answer + danh sách nguồn tài liệu.
    """
    answer = data.get("answer", "").strip()
    sources = data.get("sources", [])
    elapsed = data.get("elapsed_ms", 0)

    lines = [answer, ""]

    if sources:
        lines.append("─── Nguồn tài liệu tham khảo ───")
        seen_docs: set[str] = set()
        for i, src in enumerate(sources, 1):
            doc_id   = src.get("doc_id", "")
            fname    = src.get("file_name") or doc_id
            doc_type = src.get("doc_type") or ""
            score    = src.get("score", 0)

            # Dedup theo doc_id — chỉ liệt kê mỗi tài liệu một lần
            if doc_id in seen_docs:
                continue
            seen_docs.add(doc_id)

            line = f"[{i}] {fname}"
            if doc_type:
                line += f"  ({doc_type})"
            line += f"  — độ liên quan: {score:.0%}"
            lines.append(line)

    lines.append(f"\n⏱ {elapsed}ms")
    return "\n".join(lines)


# ---------------------------------------------------------------------------
# Tool functions — đăng ký vào FastMCP qua decorator trong main.py
# ---------------------------------------------------------------------------

async def ask_documents(
    question: Annotated[
        str,
        Field(description="Câu hỏi về nội dung tài liệu. Dùng khi cần hiểu nội dung, tìm kiếm theo ngữ nghĩa, hoặc câu hỏi mơ hồ không tìm được bằng từ khoá chính xác."),
    ],
    top_k: Annotated[
        int,
        Field(default=5, ge=1, le=20, description="Số đoạn văn bản tham khảo (mặc định 5)"),
    ] = 5,
) -> str:
    """
    Hỏi đáp thông minh trên toàn bộ kho tài liệu sử dụng RAG (Retrieval-Augmented Generation).

    Dùng tool này khi:
    - Câu hỏi về NỘI DUNG tài liệu (quy định gì, điều khoản nào, nội dung ra sao)
    - Tìm kiếm theo NGỮA NGHĨA (người ký, đơn vị liên quan, chủ đề)
    - Câu hỏi mơ hồ, dùng từ khác với văn bản gốc
    - Tổng hợp thông tin từ nhiều tài liệu

    KHÔNG dùng tool này khi:
    - Cần danh sách tài liệu theo trạng thái/loại → dùng search_documents
    - Upload/xoá tài liệu → dùng các tool quản lý tài liệu khác
    """
    try:
        data = await _call_rag_qa(
            question=question,
            top_k=top_k,
            use_hybrid=True,
        )
        return _format_result(data)
    except httpx.HTTPStatusError as e:
        logger.error("RAG service HTTP error: %s", e)
        return f"Lỗi khi truy vấn RAG service: HTTP {e.response.status_code}. Vui lòng thử lại."
    except httpx.ConnectError:
        logger.error("Không kết nối được RAG service tại %s", RAG_SERVICE_URL)
        return "Không thể kết nối đến RAG service. Hãy thử dùng search_documents thay thế."
    except Exception as e:
        logger.exception("Unexpected error in ask_documents")
        return f"Lỗi không xác định: {e}"


async def ask_document_by_id(
    question: Annotated[
        str,
        Field(description="Câu hỏi về nội dung tài liệu"),
    ],
    doc_id: Annotated[
        str,
        Field(description="ID tài liệu cụ thể cần hỏi (lấy từ kết quả search_documents)"),
    ],
) -> str:
    """
    Hỏi đáp về NỘI DUNG của một tài liệu CỤ THỂ đã biết ID.

    Dùng sau khi đã tìm được tài liệu qua search_documents và muốn
    hỏi sâu về nội dung của đúng tài liệu đó.

    Ví dụ:
    - "Điều 5 của văn bản này quy định gì?"
    - "Tóm tắt nội dung chính của tài liệu này"
    - "Ai là người chịu trách nhiệm thực hiện theo văn bản này?"
    """
    try:
        data = await _call_rag_qa(
            question=question,
            top_k=5,
            doc_ids=[doc_id],
            use_hybrid=True,
        )
        return _format_result(data)
    except httpx.ConnectError:
        return "Không thể kết nối đến RAG service. Kiểm tra lại cấu hình."
    except Exception as e:
        logger.exception("Error in ask_document_by_id")
        return f"Lỗi: {e}"
