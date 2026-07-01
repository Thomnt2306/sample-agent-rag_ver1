## 1. Project Setup

- [x] 1.1 Tạo cấu trúc thư mục `src/ocr-service/` với các package con: `engine/`, `converters/`, `extractors/`, `api/`
- [x] 1.2 Tạo file `src/ocr-service/requirements.txt` với các dependencies: `fastapi`, `uvicorn[standard]`, `python-multipart`, `paddleocr`, `paddlepaddle`, `pymupdf`, `pillow`
- [x] 1.3 Tạo các file `__init__.py` cho tất cả package con
- [x] 1.4 Tạo file `src/ocr-service/config.py` đọc env vars: `OCR_ENGINE` (default: `paddle`), `OCR_DPI` (default: `200`), `OCR_CONFIDENCE_THRESHOLD` (default: `0.5`)

## 2. PDF to Image Converter Module

- [x] 2.1 Implement `src/ocr-service/converters/pdf2image.py` với function `convert_pdf(pdf_path: str, output_dir: str, dpi: int = 200) -> list[str]` dùng PyMuPDF
- [x] 2.2 Thêm validation: raise `ValueError` nếu file không tồn tại hoặc không phải PDF hợp lệ
- [x] 2.3 Implement CLI entrypoint trong `pdf2image.py` (khối `if __name__ == "__main__":`) hỗ trợ args `<pdf_path>`, `--output-dir`, `--dpi`
- [x] 2.4 Đảm bảo module chỉ import `fitz` và `pathlib` — không phụ thuộc vào các module khác của OCR service

## 3. OCR Engine Abstraction Layer

- [x] 3.1 Implement `src/ocr-service/engine/base.py` với dataclass `OCRLine(text: str, confidence: float)`, dataclass `OCRResult(lines: list[OCRLine], page_index: int)` và computed properties `full_text`, `average_confidence`
- [x] 3.2 Implement abstract base class `OCREngine` trong `base.py` với abstract method `extract(image_path: str) -> OCRResult`
- [x] 3.3 Implement `src/ocr-service/engine/paddle_engine.py` với class `PaddleOCREngine(OCREngine)` khởi tạo model PP-OCRv5 mobile (lang="vi") trong `__init__`, implement `extract()` dùng `self.ocr.predict()`
- [x] 3.4 Implement `src/ocr-service/engine/trocr_engine.py` với class `TrOCREngine(OCREngine)` raise `NotImplementedError` trong `extract()` với message hướng dẫn
- [x] 3.5 Implement factory function `get_engine() -> OCREngine` trong `src/ocr-service/engine/__init__.py` đọc `OCR_ENGINE` env var và trả về engine instance tương ứng (singleton)

## 4. Structured Metadata Extractor

- [x] 4.1 Implement `src/ocr-service/extractors/admin_doc.py` với function `extract_admin_metadata(text: str) -> dict`
- [x] 4.2 Thêm regex pattern cho `so_van_ban` (VD: `\d+[/\\]\w+-\w+` để match "123/NQ-CP")
- [x] 4.3 Thêm regex pattern cho `ngay_ky` (VD: ngày DD tháng MM năm YYYY)
- [x] 4.4 Thêm regex pattern cho `co_quan_ban_hanh` (match các dòng đứng trên chữ ký)
- [x] 4.5 Thêm keyword matching cho `loai_van_ban`: Nghị quyết, Quyết định, Thông tư, Công văn, Chỉ thị, Thông báo
- [x] 4.6 Hàm trả về `None` cho từng field nếu pattern không match — không raise exception

## 5. API Routes

- [x] 5.1 Implement `src/ocr-service/api/routes.py` với FastAPI router, định nghĩa `POST /extract` endpoint nhận file upload (`UploadFile`) và query params `dpi: int = 200`, `confidence_threshold: float = 0.5`
- [x] 5.2 Trong `/extract`: lưu file vào temp dir, detect file type (PDF vs image), gọi `convert_pdf` nếu PDF, chạy engine `extract()` trên từng ảnh, tổng hợp kết quả, cleanup temp dir trong `finally`
- [x] 5.3 Implement `POST /extract-structured` endpoint: tái sử dụng logic `/extract` để lấy full text, sau đó gọi `extract_admin_metadata()`, trả về combined response
- [x] 5.4 Implement `GET /health` endpoint trả về `{"status": "ok", "engine": engine_name, "version": "0.1.0"}`
- [x] 5.5 Thêm HTTP error handlers: 422 cho unsupported file type, 400 cho file hỏng/empty

## 6. Application Entrypoint

- [x] 6.1 Implement `src/ocr-service/main.py` khởi tạo FastAPI app, include router từ `api/routes.py`, khởi tạo engine singleton khi startup (dùng FastAPI `lifespan` event)
- [x] 6.2 Thêm `if __name__ == "__main__": uvicorn.run(...)` để chạy trực tiếp

## 7. Testing & Verification

- [x] 7.1 Chạy service: `cd src/ocr-service && python main.py` — xác nhận startup không lỗi, model load thành công
- [x] 7.2 Test `/health` bằng curl hoặc browser: `GET http://localhost:8000/health` — expect `{"status": "ok", ...}`
- [x] 7.3 Test `/extract` với file ảnh mẫu từ `data-sample/123-nqcp.signed_images/` — xác nhận trả về text và confidence
- [x] 7.4 Test `/extract` với file PDF mẫu — xác nhận convert PDF → images → OCR pipeline hoạt động end-to-end
- [x] 7.5 Test `/extract-structured` với tài liệu hành chính — xác nhận ít nhất `so_van_ban` và `loai_van_ban` được extract đúng
- [x] 7.6 Test `python -m converters.pdf2image` CLI standalone — xác nhận output image files được tạo
- [x] 7.7 Kiểm tra Swagger UI tại `http://localhost:8000/docs` — xác nhận tất cả endpoints hiển thị đúng schema
