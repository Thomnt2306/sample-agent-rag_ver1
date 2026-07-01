"""
server_patch.py — Hướng dẫn tích hợp RAG tools vào dms-mcp/server.py
=====================================================================

Tìm file server.py (hoặc main.py) trong src/dms-mcp/ và thêm các dòng sau:

BƯỚC 1 — Thêm import (gần đầu file, sau các import hiện có):
──────────────────────────────────────────────────────────────
"""

# ── THÊM VÀO ĐẦU FILE server.py ──────────────────────────────────────────────
from rag_tool import register_rag_tools
# ─────────────────────────────────────────────────────────────────────────────


"""
BƯỚC 2 — Thêm 1 dòng sau khi tạo FastMCP instance.
Tìm đoạn code tương tự:

    mcp = FastMCP("DMS MCP Server", ...)

Và thêm ngay sau:
"""

# ── THÊM SAU DÒNG `mcp = FastMCP(...)` ──────────────────────────────────────
# Đăng ký RAG tools (ask_documents, search_documents_rag, get_rag_status)
# register_rag_tools(mcp)
# ─────────────────────────────────────────────────────────────────────────────


"""
BƯỚC 3 — Thêm biến môi trường vào docker-compose.yml, block dms-mcp:

    dms-mcp:
      environment:
        ...
        RAG_SERVICE_URL: http://rag-service:8100   ← THÊM DÒNG NÀY
        RAG_TIMEOUT: "30"                          ← Tuỳ chọn


── VÍ DỤ ĐẦY ĐỦ ─────────────────────────────────────────────────────────────

Giả sử server.py hiện tại của bạn trông như thế này:

    from mcp.server.fastmcp import FastMCP
    import httpx
    import os

    DMS_ENGINE_URL = os.environ.get("DMS_ENGINE_URL", "http://dms-engine:9090")

    mcp = FastMCP(
        "DMS MCP Server",
        instructions="...",
    )

    @mcp.tool()
    async def list_documents(...) -> str:
        ...

    @mcp.tool()
    async def search_documents(...) -> str:
        ...

    if __name__ == "__main__":
        mcp.run(transport="streamable-http", port=8011)


Sau khi patch, file sẽ là:

    from mcp.server.fastmcp import FastMCP
    import httpx
    import os
    from rag_tool import register_rag_tools          # ← THÊM

    DMS_ENGINE_URL = os.environ.get("DMS_ENGINE_URL", "http://dms-engine:9090")

    mcp = FastMCP(
        "DMS MCP Server",
        instructions="...",
    )
    register_rag_tools(mcp)                          # ← THÊM

    @mcp.tool()
    async def list_documents(...) -> str:
        ...

    @mcp.tool()
    async def search_documents(...) -> str:
        ...

    if __name__ == "__main__":
        mcp.run(transport="streamable-http", port=8011)


── KIỂM TRA SAU KHI THÊM ────────────────────────────────────────────────────

1. Rebuild container:
   docker compose up --build -d dms-mcp

2. Kiểm tra tools đã xuất hiện:
   curl -X POST http://localhost:8011/mcp \\
     -H "Content-Type: application/json" \\
     -d '{"jsonrpc":"2.0","method":"tools/list","id":1}'

   Trong response phải thấy:
   - "ask_documents"
   - "search_documents_rag"
   - "get_rag_status"

3. Test trực tiếp:
   curl -X POST http://localhost:8011/mcp \\
     -H "Content-Type: application/json" \\
     -d '{
       "jsonrpc": "2.0",
       "method": "tools/call",
       "id": 2,
       "params": {
         "name": "get_rag_status",
         "arguments": {}
       }
     }'
"""
