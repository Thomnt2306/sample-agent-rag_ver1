"""
rag_tool.py — RAG tools cho dms-mcp server.

Thêm 3 tools vào DMS MCP Server:
  - ask_documents      : Hỏi đáp thông minh theo ngữ nghĩa (RAG pipeline)
  - search_documents_rag: Kết hợp FTS + RAG, trả về cả danh sách lẫn câu trả lời
  - get_rag_status     : Kiểm tra trạng thái RAG Service và vector store

Cách dùng: import và register vào FastMCP instance trong server.py chính.
"""

import json
import httpx
import structlog
import os

logger = structlog.get_logger()

RAG_SERVICE_URL = os.environ.get("RAG_SERVICE_URL", "http://rag-service:8100")
RAG_TIMEOUT = float(os.environ.get("RAG_TIMEOUT", "30"))


# ─────────────────────────────────────────────────────────────────────────────
# Helper
# ─────────────────────────────────────────────────────────────────────────────

async def _call_rag(endpoint: str, payload: dict) -> dict:
    """Gọi RAG Service và trả về dict. Raise ValueError nếu lỗi."""
    url = f"{RAG_SERVICE_URL}{endpoint}"
    async with httpx.AsyncClient(timeout=RAG_TIMEOUT) as client:
        resp = await client.post(url, json=payload)
        resp.raise_for_status()
        return resp.json()


async def _get_rag(endpoint: str) -> dict:
    url = f"{RAG_SERVICE_URL}{endpoint}"
    async with httpx.AsyncClient(timeout=10) as client:
        resp = await client.get(url)
        resp.raise_for_status()
        return resp.json()


def _format_sources(sources: list[dict]) -> str:
    """Định dạng danh sách nguồn tài liệu thành text dễ đọc."""
    if not sources:
        return ""
    lines = ["\n\n📎 **Nguồn tài liệu:**"]
    for s in sources:
        name  = s.get("file_name") or s.get("doc_type") or s.get("doc_id", "")
        score = s.get("score")
        score_str = f" (độ liên quan: {score:.0%})" if score is not None else ""
        lines.append(f"  • {name}{score_str}")
    return "\n".join(lines)


# ─────────────────────────────────────────────────────────────────────────────
# Tool functions — được đăng ký vào FastMCP trong server.py
# ─────────────────────────────────────────────────────────────────────────────

async def ask_documents(
    question: str,
    top_k: int = 5,
    doc_id: str = "",
) -> str:
    """
    Hỏi đáp thông minh về NỘI DUNG tài liệu bằng RAG (Retrieval-Augmented Generation).

    Dùng tool này khi người dùng muốn:
    - Hỏi về thông tin CỤ THỂ trong nội dung tài liệu (số liệu, ngày tháng, điều khoản, ...)
    - Tóm tắt hoặc phân tích nội dung một tài liệu
    - Trích xuất thông tin từ văn bản OCR
    - Đặt câu hỏi tự nhiên: "hóa đơn này ghi gì?", "hợp đồng có điều khoản nào về..."

    KHÔNG dùng tool này khi:
    - Tìm kiếm theo metadata (tên file, loại, ngày upload) → dùng search_documents
    - Liệt kê danh sách tài liệu → dùng list_documents

    Args:
        question: Câu hỏi bằng tiếng Việt hoặc tiếng Anh về nội dung tài liệu.
        top_k:    Số đoạn văn bản context muốn sử dụng (1-10, mặc định 5).
        doc_id:   ID tài liệu cụ thể nếu muốn giới hạn tìm kiếm trong một tài liệu.
                  Để trống để tìm kiếm trên toàn bộ tài liệu.

    Returns:
        Câu trả lời được tổng hợp bởi AI, kèm danh sách nguồn tài liệu đã dùng.
    """
    logger.info("mcp_ask_documents", question=question[:80], top_k=top_k, doc_id=doc_id)

    if not question or not question.strip():
        return "❌ Câu hỏi không được để trống."

    payload: dict = {
        "question": question.strip(),
        "top_k": max(1, min(top_k, 10)),
    }
    if doc_id and doc_id.strip():
        payload["doc_id_filter"] = doc_id.strip()

    try:
        data = await _call_rag("/query", payload)
    except httpx.ConnectError:
        return (
            f"❌ Không kết nối được RAG Service ({RAG_SERVICE_URL}).\n"
            "Vui lòng kiểm tra service đang chạy: docker compose ps rag-service"
        )
    except httpx.HTTPStatusError as e:
        return f"❌ RAG Service lỗi HTTP {e.response.status_code}: {e.response.text[:200]}"
    except Exception as e:
        return f"❌ Lỗi khi gọi RAG Service: {e}"

    answer      = data.get("answer", "")
    sources     = data.get("sources", [])
    chunks_used = data.get("chunks_used", 0)
    model       = data.get("model", "")
    usage       = data.get("usage", {})

    if chunks_used == 0:
        return (
            "ℹ️ Không tìm thấy nội dung liên quan trong tài liệu đã index.\n\n"
            "Gợi ý:\n"
            "  • Kiểm tra tài liệu đã được upload và OCR thành công chưa.\n"
            "  • Thử lại với câu hỏi khác hoặc từ khóa khác.\n"
            "  • Gọi tool get_rag_status để kiểm tra trạng thái hệ thống."
        )

    sources_text = _format_sources(sources)
    usage_note = ""
    if usage:
        usage_note = (
            f"\n\n---\n_🔍 RAG: {chunks_used} đoạn context · "
            f"Model: {model} · "
            f"Tokens: {usage.get('input_tokens', 0)} in / {usage.get('output_tokens', 0)} out_"
        )

    return f"{answer}{sources_text}{usage_note}"


async def search_documents_rag(
    query: str,
    top_k: int = 5,
) -> str:
    """
    Tìm kiếm kết hợp: vừa trả về danh sách tài liệu liên quan (theo metadata),
    vừa hỏi đáp thông minh về nội dung (RAG).

    Dùng khi người dùng muốn:
    - Tìm xem có tài liệu nào liên quan đến chủ đề X không VÀ đọc nội dung
    - "Tìm và tóm tắt các hợp đồng về..."
    - "Có hóa đơn nào đề cập đến X không?"

    Args:
        query: Câu hỏi hoặc từ khóa tìm kiếm.
        top_k: Số chunk context tối đa (mặc định 5).

    Returns:
        Câu trả lời tổng hợp từ RAG + danh sách tài liệu liên quan.
    """
    logger.info("mcp_search_documents_rag", query=query[:80])

    if not query or not query.strip():
        return "❌ Query không được để trống."

    # Gọi RAG để lấy câu trả lời ngữ nghĩa
    try:
        rag_data = await _call_rag("/query", {
            "question": query.strip(),
            "top_k": max(1, min(top_k, 10)),
        })
    except Exception as e:
        return f"❌ Lỗi RAG Service: {e}"

    answer      = rag_data.get("answer", "")
    sources     = rag_data.get("sources", [])
    chunks_used = rag_data.get("chunks_used", 0)

    # Tổng hợp output
    parts = []

    if chunks_used > 0 and answer:
        parts.append(f"## 🤖 Trả lời từ nội dung tài liệu\n\n{answer}")
    else:
        parts.append("ℹ️ Không tìm thấy nội dung liên quan trong vector store.")

    if sources:
        parts.append("## 📂 Tài liệu liên quan\n")
        seen = set()
        for s in sources:
            doc_id   = s.get("doc_id", "")
            if doc_id in seen:
                continue
            seen.add(doc_id)
            name  = s.get("file_name") or s.get("doc_type") or doc_id
            score = s.get("score")
            score_str = f" — {score:.0%} phù hợp" if score is not None else ""
            parts.append(f"  • **{name}**{score_str} (ID: `{doc_id}`)")

    return "\n\n".join(parts)


async def get_rag_status() -> str:
    """
    Kiểm tra trạng thái RAG Service và số lượng tài liệu đã được index.

    Dùng khi:
    - Người dùng hỏi "RAG có đang chạy không?"
    - Cần biết có bao nhiêu tài liệu đã được index vào vector store
    - Debug khi ask_documents không trả về kết quả

    Returns:
        Thông tin trạng thái RAG Service và ChromaDB.
    """
    logger.info("mcp_get_rag_status")
    try:
        data = await _get_rag("/health")
        status     = data.get("status", "unknown")
        vs         = data.get("vector_store", {})
        total      = vs.get("total_chunks", 0)
        collection = vs.get("collection", "")

        icon = "✅" if status == "ok" else "⚠️"
        return (
            f"{icon} **RAG Service**: {status}\n"
            f"📦 **Vector Store**: {collection}\n"
            f"📄 **Số chunks đã index**: {total:,}\n"
            f"🔗 **URL**: {RAG_SERVICE_URL}"
        )
    except httpx.ConnectError:
        return (
            f"❌ **RAG Service không phản hồi** ({RAG_SERVICE_URL})\n"
            "Chạy: `docker compose up -d rag-service` để khởi động."
        )
    except Exception as e:
        return f"❌ Lỗi kiểm tra RAG Service: {e}"


# ─────────────────────────────────────────────────────────────────────────────
# Registration helper — gọi từ server.py
# ─────────────────────────────────────────────────────────────────────────────

def register_rag_tools(mcp) -> None:
    """
    Đăng ký tất cả RAG tools vào FastMCP instance.

    Gọi hàm này trong server.py của dms-mcp sau khi tạo `mcp = FastMCP(...)`:

        from rag_tool import register_rag_tools
        register_rag_tools(mcp)
    """
    mcp.tool()(ask_documents)
    mcp.tool()(search_documents_rag)
    mcp.tool()(get_rag_status)
    logger.info("rag_tools_registered", count=3)
