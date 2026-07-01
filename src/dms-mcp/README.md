# dms-mcp

MCP server (FastMCP) cung cấp giao diện chuẩn hóa cho AI agent tương tác với DMS Engine.  
Thay vì agent gọi REST API thô, `dms-mcp` expose semantic **tools**, **prompts**, và **resources** giúp agent review, hiệu chỉnh tiếng Việt, và approve tài liệu OCR.

---

## Nhanh về những gì MCP này cung cấp

### 9 Tools

| Tool | Mô tả |
|---|---|
| `list_pending_documents` | Liệt kê tài liệu `needs_review`, hỗ trợ phân trang và lọc theo `doc_type` |
| `get_document_for_review` | Lấy toàn bộ nội dung tài liệu + `text_quality_hint` (đánh giá chất lượng diacritics) |
| `update_document_text` | Cập nhật `extracted_text` bằng bản hiệu chỉnh tiếng Việt đã sửa dấu |
| `update_document_metadata` | Cập nhật `doc_type` và `entities` (số hiệu, ngày ban hành, ...) |
| `update_document_summary` | Lưu bản tóm tắt nội dung tài liệu do agent tạo ra |
| `approve_document` | Chuyển trạng thái tài liệu sang `completed` (idempotent) |
| `reject_document` | Chuyển trạng thái sang `failed` với lý do từ chối bắt buộc |
| `get_document_statistics` | Thống kê số lượng tài liệu theo từng trạng thái |
| `search_documents` | Tìm kiếm full-text trong tài liệu đã `completed` |

### 4 Prompts

| Prompt | Arguments | Mô tả |
|---|---|---|
| `review_assistant_system` | _(none)_ | System prompt cấu hình agent là DMS Review Assistant |
| `correct_vietnamese_text` | `raw_text`, `filename` | Prompt yêu cầu LLM phục hồi diacritics tiếng Việt |
| `extract_document_metadata` | `corrected_text` | Prompt yêu cầu LLM trích xuất metadata có cấu trúc |
| `summarize_document_content` | `corrected_text`, `doc_type` | Prompt yêu cầu LLM tạo bản tóm tắt 3–5 câu bằng tiếng Việt |

### 4 Resources

| URI | Mô tả |
|---|---|
| `dms://queue/needs_review` | Danh sách tóm tắt tài liệu chờ review, có kèm `quality_level` |
| `dms://document/{id}` | Chi tiết đầy đủ một tài liệu + `text_quality_hint` |
| `dms://statistics` | Tổng hợp số lượng tài liệu theo trạng thái |
| `dms://config/quality_thresholds` | Cấu hình ngưỡng đánh giá chất lượng (static JSON) |

---

## Luồng review điển hình

```
agent → list_pending_documents          # Tìm tài liệu cần review
agent → get_document_for_review(id)     # Đọc nội dung + text_quality_hint
  if quality_level == "poor"|"degraded":
    agent → correct_vietnamese_text prompt
    agent → update_document_text(id, corrected)
agent → summarize_document_content prompt  # Tạo bản tóm tắt
agent → update_document_summary(id, summary)   # Lưu tóm tắt
agent → extract_document_metadata prompt
agent → update_document_metadata(id, doc_type, entities)
agent → approve_document(id)            # Kết thúc chu kỳ review
```

---

## Cài đặt & chạy local (stdio)

### Yêu cầu

- Python 3.11+
- DMS Engine đang chạy tại `http://localhost:8080` (hoặc override bằng env var)

### Cài dependencies

```bash
cd src/dms-mcp
pip install -r requirements.txt
```

### Chạy server (stdio — dùng với VS Code MCP hoặc LM Studio)

```bash
cd src/dms-mcp
DMS_ENGINE_URL=http://localhost:8080 python main.py
```

### Chạy server (HTTP — dùng với MCP Inspector hoặc client HTTP)

```bash
cd src/dms-mcp
DMS_ENGINE_URL=http://localhost:8080 python main.py --transport streamable-http
# Server lắng nghe tại http://localhost:8011/mcp
```

---

## Biến môi trường

| Biến | Mặc định | Mô tả |
|---|---|---|
| `DMS_ENGINE_URL` | `http://dms-engine:8080` | URL gốc của DMS Engine REST API |
| `MCP_PORT` | `8011` | Port HTTP khi dùng Streamable-HTTP transport |

---

## Kết nối VS Code

Thêm vào `.vscode/mcp.json` hoặc `settings.json` (`github.copilot.chat.mcp.servers`):

```json
{
  "dmsMcp": {
    "type": "stdio",
    "command": "/path/to/.venv/Scripts/python.exe",
    "args": ["/path/to/src/dms-mcp/main.py"],
    "env": { "DMS_ENGINE_URL": "http://localhost:8080" }
  }
}
```

Xem ví dụ đầy đủ: [`configs/mcp/mcp.vscode.example.json`](../../configs/mcp/mcp.vscode.example.json)

---

## Docker

```bash
# Build và chạy toàn bộ stack
docker compose up dms-mcp

# Server MCP HTTP tại http://localhost:8011/mcp
```

`dms-mcp` phụ thuộc `dms-engine` (`depends_on: dms-engine`). DMS Engine phải healthy trước khi MCP server khởi động.

---

## text_quality_hint — Đánh giá chất lượng tiếng Việt

`get_document_for_review` trả về thêm field `text_quality_hint`:

```json
{
  "diacritic_ratio": 0.08,
  "quality_level": "poor",
  "correction_recommended": true
}
```

| `quality_level` | `diacritic_ratio` | Hành động đề xuất |
|---|---|---|
| `good` | ≥ 0.20 | Approve trực tiếp |
| `degraded` | 0.08–0.19 | Hiệu chỉnh trước khi approve |
| `poor` | < 0.08 | Hiệu chỉnh, hoặc reject nếu không đọc được |

`diacritic_ratio` = tỉ lệ ký tự alpha có dấu / tổng ký tự alpha trong văn bản.
