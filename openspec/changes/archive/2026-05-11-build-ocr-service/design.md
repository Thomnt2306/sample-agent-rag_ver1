## Context

Hệ thống demo Agentic AI (dự án `sample-agent`) đang xây dựng theo kiến trúc ba tầng: Service Layer → MCP Layer → Agent Layer. OCR Service là thành phần đầu tiên cần hoàn thiện ở tầng dưới cùng để các tầng trên có thể được xây dựng và kiểm thử.

Đã có sẵn script `src/experiment/paddleocr/pdf_ocr_vi.py` chạy thành công trên môi trường hiện tại với PaddleOCR PP-OCRv5, xác nhận rằng PaddleOCR hoạt động đúng trên môi trường Windows 11 này. Output mẫu tại `src/experiment/paddleocr/output/page_001_res.json` cho thấy format kết quả OCR gồm `dt_polys`, `rec_texts`, `rec_scores`.

Mục tiêu là **demo, không phải production** — ưu tiên chạy được, dễ hiểu, dễ thay thế engine.

## Goals / Non-Goals

**Goals:**
- HTTP API service chạy local, phục vụ MCP Layer gọi vào
- Hai endpoint chức năng: full-text extraction và structured metadata extraction
- Module `pdf2image` tách biệt, tái sử dụng độc lập
- Plugin architecture cho OCR backend (PaddleOCR là default, TrOCR là alternative)
- Hỗ trợ đầu vào PDF nhiều trang và ảnh đơn (JPEG/PNG)
- Endpoint `/health` cho monitoring

**Non-Goals:**
- Độ chính xác OCR cao (demo, không phải production)
- Authentication/authorization cho API
- Xử lý concurrent cao, queue, async worker
- Lưu trữ file lâu dài (chỉ xử lý in-memory hoặc temp file)
- Tích hợp GPU (CPU-only để chạy được trên mọi máy)
- Hỗ trợ ngôn ngữ khác ngoài tiếng Việt trong demo ban đầu

## Decisions

### D1: Framework API — FastAPI

**Quyết định:** Dùng FastAPI thay vì Flask hay Django.

**Lý do:** FastAPI cung cấp schema tự động (OpenAPI/Swagger), async support, và `python-multipart` cho file upload — phù hợp với nhu cầu nhận file upload. Dự án hiện tại (`src/experiment/ocr_dms_lab/server.py`) cũng đã dùng FastAPI, giữ consistency.

**Thay thế đã cân nhắc:** Flask — đơn giản hơn nhưng không có auto-docs và cần thêm nhiều boilerplate cho file upload.

---

### D2: OCR Engine Default — PaddleOCR PP-OCRv5 Mobile

**Quyết định:** Dùng `PP-OCRv5_mobile_det` + `PP-OCRv5_mobile_rec` với `lang="vi"`.

**Lý do:** Đã xác nhận chạy được trên môi trường hiện tại qua `pdf_ocr_vi.py`. Model mobile nhỏ hơn (~100MB), CPU-friendly, đủ chính xác cho mục đích demo. Model đã có sẵn trong cache local.

**Thay thế đã cân nhắc:** TrOCR (Microsoft) — chính xác hơn với handwriting nhưng phụ thuộc transformers/torch, nặng hơn nhiều. Tesseract — nhẹ nhưng kém với tiếng Việt có dấu.

---

### D3: Plugin Architecture cho Engine

**Quyết định:** Định nghĩa abstract base class `OCREngine` với method `extract(image_path) -> OCRResult`. Các engine cụ thể (PaddleOCREngine, TrOCREngine) implement class này. Service chọn engine qua config/env var `OCR_ENGINE=paddle|trocr`.

```
src/ocr-service/
├── engine/
│   ├── base.py          # Abstract OCREngine, OCRResult dataclass
│   ├── paddle_engine.py # PaddleOCR implementation
│   └── trocr_engine.py  # TrOCR implementation (stub/optional)
├── converters/
│   └── pdf2image.py     # PDF → images module (standalone)
├── extractors/
│   └── admin_doc.py     # Structured extraction cho văn bản hành chính
├── api/
│   └── routes.py        # FastAPI routes
├── config.py            # Settings từ env vars
└── main.py              # Entrypoint
```

**Lý do:** Swap engine chỉ cần thay 1 config value, không đụng vào API contract hay business logic. Quan trọng cho mục tiêu demo "thay thế engine dễ dàng".

---

### D4: Structured Extraction — Rule-based Regex

**Quyết định:** Dùng regex patterns để trích xuất các trường văn bản hành chính từ full-text OCR output, không dùng LLM hay NER model riêng.

**Lý do:** Demo cần chạy nhanh, không phụ thuộc thêm API. Văn bản hành chính Việt Nam có format tương đối chuẩn (Số/KH, Hà Nội ngày... tháng... năm..., chữ ký v.v.). Đủ dùng cho demo và là baseline để agent layer so sánh.

**Các trường trích xuất:**
- `so_van_ban` (số/ký hiệu văn bản, VD: "123/NQ-CP")
- `ngay_ky` (ngày ký ban hành)
- `co_quan_ban_hanh` (cơ quan ban hành)
- `nguoi_ky` (người ký)
- `trich_yeu` (trích yếu nội dung)
- `loai_van_ban` (Nghị quyết, Quyết định, Thông tư, v.v.)

**Thay thế đã cân nhắc:** Dùng LLM để extract — chính xác hơn nhưng thêm phụ thuộc và phức tạp, không phù hợp ở tầng Service Layer.

---

### D5: PDF to Image — PyMuPDF (fitz)

**Quyết định:** Dùng PyMuPDF (`fitz`) để convert PDF → PNG, đóng gói trong `converters/pdf2image.py`.

**Lý do:** Không cần cài Poppler (thường gây vấn đề trên Windows). Đã xác nhận hoạt động trong `pdf_ocr_vi.py`. Module được thiết kế có thể import độc lập (`from converters.pdf2image import convert_pdf`) hoặc gọi CLI.

---

### D6: File Handling — Temp Files, Không Persist

**Quyết định:** File upload được lưu vào `tempfile.mkdtemp()`, xử lý xong thì xóa. Không có storage layer.

**Lý do:** OCR Service là stateless processor, không cần lưu file. DMS Service chịu trách nhiệm lưu trữ. Tránh disk accumulation trong môi trường demo.

## Risks / Trade-offs

- **[Risk] PaddleOCR khởi động chậm** (tải model ~2-5s lần đầu) → Mitigation: Khởi tạo engine một lần khi service start (singleton), không khởi tạo lại theo request
- **[Risk] Temp file cleanup thất bại khi exception** → Mitigation: Dùng `try/finally` hoặc context manager (`tempfile.TemporaryDirectory`)
- **[Risk] Regex extraction thiếu chính xác với văn bản OCR có lỗi** → Mitigation: Trả về `null` cho field không extract được, không raise error; agent layer tự quyết định xử lý
- **[Risk] Memory usage cao khi xử lý PDF nhiều trang** → Mitigation: Xử lý tuần tự từng trang, không load tất cả ảnh vào RAM cùng lúc
- **[Trade-off] CPU-only → xử lý chậm hơn GPU** → Acceptable cho demo; throughput không phải mục tiêu

## Open Questions

- TrOCR engine stub có cần chạy thật hay chỉ cần interface placeholder? → Quyết định: Placeholder với `raise NotImplementedError` là đủ cho Phase 1
- DPI mặc định cho PDF conversion? → Kế thừa từ `pdf_ocr_vi.py`: 200 DPI (có thể override qua query param)
