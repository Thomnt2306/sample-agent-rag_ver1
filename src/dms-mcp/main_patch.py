"""
Hướng dẫn tích hợp ask_documents vào main.py của dms-mcp.

Tìm file: src/dms-mcp/main.py
Thêm các đoạn được đánh dấu [THÊM] vào đúng vị trí.
"""

# ============================================================
# [THÊM] 1. Import ở đầu file, cạnh các import hiện có
# ============================================================
from tools.ask_documents import ask_documents, ask_document_by_id

# ============================================================
# [THÊM] 2. Đăng ký tool — thêm vào SAU khi đã tạo mcp object
#
# Cấu trúc dms-mcp hiện tại (FastMCP, Streamable-HTTP):
#
#   mcp = FastMCP("DMS MCP Server")
#
#   @mcp.tool()
#   async def search_documents(...):    ← tool hiện có
#       ...
#
# Thêm 2 tool mới ngay sau các tool hiện có:
# ============================================================

# Cách 1 — dùng decorator wrapper (nếu FastMCP yêu cầu decorator)
# Thêm đoạn này vào main.py:

"""
@mcp.tool()
async def ask_documents_tool(
    question: str,
    top_k: int = 5,
) -> str:
    \"\"\"
    Hỏi đáp thông minh trên toàn bộ kho tài liệu sử dụng RAG.

    Dùng tool này khi:
    - Câu hỏi về NỘI DUNG tài liệu (quy định gì, điều khoản nào, nội dung ra sao)
    - Tìm kiếm theo NGỮA NGHĨA (ví dụ: "ông Hưng ký" → tìm được "Lê Minh Hưng")
    - Câu hỏi mơ hồ, dùng từ khác với văn bản gốc
    - Tổng hợp thông tin từ nhiều tài liệu

    KHÔNG dùng khi cần danh sách tài liệu theo filter → dùng search_documents.
    \"\"\"
    from tools.ask_documents import ask_documents as _ask
    return await _ask(question=question, top_k=top_k)


@mcp.tool()
async def ask_document_by_id_tool(
    question: str,
    doc_id: str,
) -> str:
    \"\"\"
    Hỏi đáp về nội dung của một tài liệu CỤ THỂ đã biết ID.

    Dùng sau khi đã tìm được tài liệu qua search_documents
    và muốn hỏi sâu về nội dung của đúng tài liệu đó.

    Ví dụ workflow:
      1. search_documents("1125/QĐ-TTg") → lấy doc_id
      2. ask_document_by_id(question="Mục tiêu đến 2030 là gì?", doc_id=...)
    \"\"\"
    from tools.ask_documents import ask_document_by_id as _ask_by_id
    return await _ask_by_id(question=question, doc_id=doc_id)
"""

# ============================================================
# Cách 2 — nếu dms-mcp dùng mcp.add_tool() thay vì decorator
# ============================================================

"""
from tools.ask_documents import ask_documents, ask_document_by_id

mcp.add_tool(ask_documents)
mcp.add_tool(ask_document_by_id)
"""

# ============================================================
# [THÊM] 3. Biến môi trường — thêm vào docker-compose.rag.yml
#           (đã có sẵn trong file docker-compose.rag.yml)
# ============================================================

"""
dms-mcp:
  environment:
    RAG_SERVICE_URL: http://rag-service:8000
    RAG_TIMEOUT: "30"
"""
