# Hướng dẫn tích hợp ask_documents vào dms-mcp

## Cách 1 — Chạy script tự động (khuyến nghị)

```bash
# Copy 2 file vào src/dms-mcp/
cp tool_ask_documents.py  path/to/sample-agent/src/dms-mcp/
cp patch_server.py        path/to/sample-agent/src/dms-mcp/

# Chạy patch
cd path/to/sample-agent/src/dms-mcp/
python patch_server.py
```

---

## Cách 2 — Thêm thủ công

Mở file server chính của dms-mcp (main.py hoặc server.py), thêm:

### Bước A — Thêm import (sau các import hiện có)

```python
from tool_ask_documents import ask_documents, TOOL_NAME, TOOL_DESCRIPTION
```

### Bước B — Đăng ký tool

Tìm đoạn khai báo FastMCP và thêm ngay sau:

```python
# Nếu dùng mcp.add_tool():
mcp.add_tool(ask_documents, name=TOOL_NAME, description=TOOL_DESCRIPTION)

# Nếu dùng @mcp.tool() decorator:
@mcp.tool(name="ask_documents", description=TOOL_DESCRIPTION)
async def ask_documents_tool(
    question: str,
    top_k: int = 5,
    doc_ids: list[str] | None = None,
    use_hybrid: bool = True,
) -> str:
    return await ask_documents(question, top_k, doc_ids, use_hybrid)
```

---

## Bước 3 — Thêm RAG_SERVICE_URL vào docker-compose.rag.yml

Đã có trong docker-compose.rag.yml (section dms-mcp):

```yaml
dms-mcp:
  environment:
    RAG_SERVICE_URL: http://rag-service:8000
```

---

## Bước 4 — Rebuild và restart

```bash
docker compose -f docker-compose.yml -f docker-compose.rag.yml \
  up --build -d dms-mcp
```

---

## Bước 5 — Verify tool được đăng ký

```bash
# Kiểm tra MCP tool list
curl http://localhost:8011/mcp \
  -H "Content-Type: application/json" \
  -d '{"jsonrpc":"2.0","method":"tools/list","id":1}'

# Phải thấy "ask_documents" trong danh sách tools
```

---

## Test end-to-end

Vào chatbot UI và thử:

```
"tìm tài liệu ông Hưng ký"           ← lần trước fail, giờ phải pass
"văn bản về an ninh phi truyền thống" ← semantic search
"tóm tắt quyết định 1125"             ← nội dung cụ thể
```
