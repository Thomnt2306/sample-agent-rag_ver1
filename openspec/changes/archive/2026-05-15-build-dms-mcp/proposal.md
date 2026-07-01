## Why

DMS Engine hiện tại không có giao diện chuẩn để AI agent tương tác — agent phải gọi REST API thô, không có semantic descriptions, không có prompts hỗ trợ reasoning. `dms-mcp` giải quyết điều này bằng cách cung cấp một MCP server chuẩn hóa, đóng vai trò "ngôn ngữ chung" giữa AI agent và DMS Engine, cho phép xây dựng DMS Review Assistant trên nền LangGraph.

## What Changes

- Thêm mới Python service `dms-mcp` (FastMCP) tại `src/dms-mcp/` — MCP server với 9 tools, 4 prompts, 4 resources
- `dms-mcp` gọi DMS Engine qua HTTP, không expose OCR Service trực tiếp ra ngoài
- DMS Engine cần cho phép PATCH `extracted_text` để agent ghi kết quả hiệu chỉnh tiếng Việt ngược lại DB
- DMS Engine cần luôn set `status = needs_review` sau OCR thành công (thay vì auto-approve theo confidence) — **BREAKING** thay đổi hành vi trạng thái tài liệu sau upload
- `dms-mcp` tính `text_quality_hint` (diacritic ratio) khi trả dữ liệu tài liệu, giúp agent quyết định có cần correction hay không mà không cần gọi thêm tool
- DMS Engine bổ sung endpoint chuyên biệt `PATCH /api/documents/{id}/summary` để cập nhật trường `summarized_text`
- `dms-mcp` bổ sung tool `update_document_summary` — agent lấy nội dung đầy đủ tài liệu, tự tạo bản tóm tắt, và lưu lại qua tool này

## Capabilities

### New Capabilities

- `dms-mcp`: MCP server (FastMCP, Streamable-HTTP + stdio) cung cấp 9 tools, 4 prompts, 4 resources cho AI agent tương tác với kho tài liệu DMS
- `summarize_document_workflow`: Agent workflow — `get_document_for_review` → agent tạo tóm tắt → `update_document_summary` — lưu summary vào trường `summarized_text` của tài liệu

### Modified Capabilities

- `dms-document-crud`: Bổ sung hỗ trợ PATCH field `extracted_text` trong endpoint cập nhật tài liệu; bổ sung endpoint chuyên biệt `PATCH /api/documents/{id}/summary` để cập nhật `summarized_text`
- `dms-ocr-integration`: Thay đổi logic quyết định trạng thái sau OCR — luôn set `needs_review` thay vì auto-approve dựa trên confidence score của PaddleOCR

## Impact

- **Mã nguồn mới:** `src/dms-mcp/` (Python, FastMCP)
- **Sửa đổi:** `src/dms-engine/Services/OcrService.cs` (logic trạng thái), `src/dms-engine/Controllers/DocumentsController.cs` (PATCH endpoint + endpoint summary mới)
- **Cấu hình:** `configs/mcp/` (đã có example files), `docker-compose.yml` (thêm service `dms-mcp`)
- **Dependencies:** `fastmcp`, `httpx`, `pydantic` (Python); DMS Engine :8080 phải chạy trước khi khởi động `dms-mcp`
- **API thay đổi:** PATCH endpoint chấp nhận thêm field `extracted_text`; endpoint mới `PATCH /api/documents/{id}/summary` chấp nhận `{"summarized_text": "..."}`
- **Hành vi thay đổi:** Upload file → trước đây có thể ra `completed`, nay luôn ra `needs_review`
