## Why

Hệ thống demo Agentic AI cần một OCR engine thực tế để minh họa luồng xử lý tài liệu từ đầu đến cuối — từ tiếp nhận file PDF/ảnh, trích xuất nội dung, đến lưu trữ vào DMS. Hiện tại chưa có service OCR nào trong hệ thống, trong khi tầng MCP và Agent Layer không thể được xây dựng và kiểm thử nếu thiếu Service Layer thực sự chạy được.

## What Changes

- Xây dựng mới `ocr-service` tại `src/ocr-service/` — HTTP API service cung cấp khả năng OCR cho toàn hệ thống
- Tích hợp PaddleOCR (PP-OCRv5) làm backend engine mặc định, với kiến trúc plugin cho phép thay thế bằng TrOCR hoặc engine khác
- Đóng gói module `pdf2image` độc lập, tái sử dụng được bởi các service khác trong hệ thống
- Cung cấp hai API endpoint chính:
  - `POST /extract` — trích xuất toàn văn (raw text + confidence score)
  - `POST /extract-structured` — trích xuất metadata văn bản hành chính (số văn bản, ngày, cơ quan ban hành, trích yếu, v.v.)
  - `GET /health` — kiểm tra trạng thái service
- Hỗ trợ đầu vào: file PDF (nhiều trang) và ảnh (JPEG, PNG)

## Capabilities

### New Capabilities

- `ocr-extract-fulltext`: Tiếp nhận file PDF hoặc ảnh, chạy OCR toàn trang, trả về full text và confidence score tổng hợp
- `ocr-extract-structured`: Phân tích và trích xuất các trường metadata đặc thù của văn bản hành chính Việt Nam (số/ký hiệu, ngày ký, cơ quan ban hành, người ký, trích yếu nội dung, loại văn bản)
- `pdf-to-image`: Module chuyển đổi PDF sang ảnh (PyMuPDF/fitz), đóng gói độc lập, có thể gọi standalone hoặc import như library
- `ocr-engine-abstraction`: Interface/plugin layer cho phép swap giữa PaddleOCR, TrOCR và các backend OCR khác mà không thay đổi API contract

### Modified Capabilities

*(Không có — đây là service mới hoàn toàn)*

## Impact

- **Code mới**: `src/ocr-service/` — FastAPI application với các module: `engine/`, `converters/`, `extractors/`, `api/`
- **Dependencies mới**: `paddleocr`, `paddlepaddle`, `pymupdf`, `fastapi`, `uvicorn`, `pillow`, `python-multipart`
- **Tích hợp với MCP Layer**: `ocr-mcp` server (Phase 2) sẽ gọi HTTP API của service này
- **Tham khảo**: Kế thừa logic từ `src/experiment/paddleocr/pdf_ocr_vi.py` (đã chạy thành công) và kết quả mẫu tại `src/experiment/paddleocr/output/page_001_res.json`
- **Không ảnh hưởng**: `src/experiment/ocr_dms_lab/` (service DMS hiện tại), các config MCP hiện có
