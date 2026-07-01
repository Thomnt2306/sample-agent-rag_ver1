## 1. DMS Engine — Sửa OcrService

- [x] 1.1 Mở `src/dms-engine/Services/OcrService.cs`, tìm logic quyết định status theo confidence
- [x] 1.2 Thay thế confidence threshold switch bằng: OCR thành công → `"needs_review"`, OCR thất bại → `"failed"`
- [x] 1.3 Giữ nguyên việc lưu `confidence` vào DB (chỉ bỏ việc dùng nó để quyết định status)
- [ ] 1.4 Chạy DMS Engine và upload một file test, xác nhận status = `needs_review`

## 2. DMS Engine — Thêm PATCH extracted_text

- [x] 2.1 Mở `src/dms-engine/Controllers/DocumentsController.cs`, tìm PATCH endpoint
- [x] 2.2 Thêm case `extracted_text` vào danh sách fields được phép cập nhật
- [x] 2.3 Xử lý cả `null` value (clear field) lẫn string value
- [ ] 2.4 Test với `curl` hoặc Postman: `PATCH /api/documents/:id` với `{"extracted_text": "..."}` → HTTP 200

## 3. Khởi tạo cấu trúc `src/dms-mcp/`

- [x] 3.1 Tạo thư mục `src/dms-mcp/` với các package directories: `tools/`, `prompts/`, `resources/`, `quality/`
- [x] 3.2 Tạo `src/dms-mcp/requirements.txt` với các dependencies: `fastmcp`, `httpx`, `pydantic`
- [x] 3.3 Tạo `src/dms-mcp/config.py` — env vars: `DMS_ENGINE_URL` (default `http://dms-engine:8080`), port `8011`
- [x] 3.4 Tạo `src/dms-mcp/client.py` — httpx wrapper cho DMS Engine API với error handling

## 4. Quality Detector

- [x] 4.1 Tạo `src/dms-mcp/quality/detector.py`
- [x] 4.2 Implement hàm `compute_diacritic_ratio(text: str) -> float` — đếm ký tự có dấu tiếng Việt / tổng ký tự alpha
- [x] 4.3 Implement hàm `compute_text_quality_hint(text: str) -> dict` — trả về `{ diacritic_ratio, quality_level, correction_recommended }`
- [x] 4.4 Ngưỡng (đã hiệu chỉnh qua đo đạc thực tế): `ratio >= 0.20` → `"good"`, `0.08 <= r < 0.20` → `"degraded"`, `r < 0.08` → `"poor"`
- [x] 4.5 Unit test: test với văn bản tiếng Việt đầy đủ dấu, văn bản mất dấu, và văn bản tiếng Anh

## 5. MCP Tools — Documents

- [x] 5.1 Tạo `src/dms-mcp/tools/documents.py`
- [x] 5.2 Implement `list_pending_documents` tool với params: `limit`, `offset`, `doc_type`, `sort_by`, `sort_order`
- [x] 5.3 Implement `get_document_for_review` tool — gọi `GET /api/documents/:id` và inject `text_quality_hint`
- [x] 5.4 Implement `update_document_text` tool — gọi `PATCH /api/documents/:id` với `extracted_text` và lưu `correction_note` vào metadata
- [x] 5.5 Implement `update_document_metadata` tool — gọi `PATCH /api/documents/:id` với `doc_type` và `entities`

## 6. MCP Tools — Workflow & Stats

- [x] 6.1 Tạo `src/dms-mcp/tools/workflow.py`
- [x] 6.2 Implement `approve_document` tool — PATCH status → `completed`
- [x] 6.3 Implement `reject_document` tool — PATCH status → `failed`, validate `reason` không rỗng
- [x] 6.4 Tạo `src/dms-mcp/tools/stats.py`
- [x] 6.5 Implement `get_document_statistics` tool — aggregate counts từ DMS Engine
- [x] 6.6 Implement `search_documents` tool — gọi search endpoint DMS Engine

## 7. MCP Prompts

- [x] 7.1 Tạo `src/dms-mcp/prompts/review.py`
- [x] 7.2 Implement prompt `review_assistant_system` (no arguments) với system prompt text từ proposal
- [x] 7.3 Implement prompt `correct_vietnamese_text` với arguments `raw_text` và `filename`
- [x] 7.4 Implement prompt `extract_document_metadata` với argument `corrected_text`

## 8. MCP Resources

- [x] 8.1 Tạo `src/dms-mcp/resources/dms.py`
- [x] 8.2 Implement resource `dms://queue/needs_review` — summary list of pending documents
- [x] 8.3 Implement resource `dms://document/{id}` — full document detail
- [x] 8.4 Implement resource `dms://statistics` — aggregate counts
- [x] 8.5 Implement resource `dms://config/quality_thresholds` — static JSON config

## 9. FastMCP Server Entry Point

- [x] 9.1 Tạo `src/dms-mcp/main.py` — khởi tạo FastMCP server, register tất cả tools/prompts/resources
- [x] 9.2 Cấu hình startup: đọc transport từ env/flag (`stdio` default, `streamable-http` với `--transport` flag)
- [x] 9.3 Tạo `src/dms-mcp/__init__.py`
- [ ] 9.4 Test local với stdio: chạy `python main.py`, kết nối từ VS Code MCP config

## 10. Dockerfile & Docker Compose

- [x] 10.1 Tạo `src/dms-mcp/Dockerfile` — Python 3.11 slim base, install requirements, expose port 8011
- [x] 10.2 Thêm service `dms-mcp` vào `docker-compose.yml` với `depends_on: dms-engine`
- [x] 10.3 Cấu hình env vars trong docker-compose: `DMS_ENGINE_URL=http://dms-engine:8080`
- [ ] 10.4 Test `docker compose up dms-mcp` — verify server starts và responds trên port 8011

## 11. MCP Config Files

- [x] 11.1 Cập nhật `configs/mcp/mcp.vscode.example.json` với entry cho `dms-mcp` (stdio transport)
- [x] 11.2 Cập nhật `configs/mcp/mcp.vscode.http.example.json` với entry cho `dms-mcp` (HTTP transport)
- [x] 11.3 Cập nhật `configs/mcp/mcp.lmstudio.example.json` và `mcp.lmstudio.http.example.json` tương tự

## 12. README & Integration Test

- [x] 12.1 Tạo `src/dms-mcp/README.md` — hướng dẫn setup, env vars, chạy local và Docker
- [ ] 12.2 Test end-to-end: upload file → DMS Engine set `needs_review` → gọi `list_pending_documents` qua MCP → nhận kết quả đúng
- [ ] 12.3 Test `get_document_for_review` với file mẫu `123-nqcp.pdf` — verify `quality_level = "poor"` (text mất dấu)
- [ ] 12.4 Test full cycle: `update_document_text` → `approve_document` → `search_documents` tìm thấy document

## 13. DMS Engine — Endpoint cập nhật summarized_text

- [x] 13.1 Mở `src/dms-engine/Controllers/DocumentsController.cs`, thêm endpoint `PATCH /api/documents/{id}/summary`
- [x] 13.2 Endpoint nhận body `{"summarized_text": "<nội dung tóm tắt>"}`, validate không được để trống
- [x] 13.3 Endpoint hỗ trợ `null` value để xoá summary hiện tại
- [x] 13.4 Trả về HTTP 200 với document record đã cập nhật, HTTP 404 nếu không tìm thấy document

## 14. DMS MCP — Tool update_document_summary

- [x] 14.1 Mở `src/dms-mcp/tools/documents.py`, thêm hàm `update_document_summary`
- [x] 14.2 Tool nhận `document_id` và `summary_text` (string bắt buộc)
- [x] 14.3 Tool gọi client helper mới `patch_document_summary` → `PATCH /api/documents/{id}/summary`
- [x] 14.4 Trả về `{ id, status: "updated", summary_length }` khi thành công
- [x] 14.5 Cập nhật `src/dms-mcp/client.py` — thêm hàm `patch_document_summary(document_id, summary_text)`

## 15. DMS MCP — Prompt summarize_document_content

- [x] 15.1 Mở `src/dms-mcp/prompts/review.py`, thêm prompt `summarize_document_content`
- [x] 15.2 Prompt nhận argument `corrected_text` và `doc_type` (optional)
- [x] 15.3 Prompt hướng dẫn LLM tạo bản tóm tắt ngắn gọn (3–5 câu) bằng tiếng Việt, phù hợp để lưu vào trường summary

## 16. Cập nhật README

- [x] 16.1 Cập nhật `src/dms-mcp/README.md` — bổ sung tool `update_document_summary` vào bảng Tools và mô tả workflow tóm tắt tài liệu
