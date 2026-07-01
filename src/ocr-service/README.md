# OCR Service

HTTP API service cung cấp khả năng OCR (nhận dạng văn bản) cho file PDF và hình ảnh, với hỗ trợ trích xuất metadata có cấu trúc từ văn bản hành chính tiếng Việt.

- **Engine mặc định:** PaddleOCR PP-OCRv5 Mobile (CPU)
- **Framework:** FastAPI + Uvicorn
- **Port mặc định:** `8000`

---

## Cài đặt

```bash
# Từ thư mục gốc của dự án
pip install -r src/ocr-service/requirements.txt
```

---

## Chạy service

```bash
# Cách 1 — chạy trực tiếp
cd src/ocr-service
python main.py

# Cách 2 — chạy bằng uvicorn (từ thư mục gốc)
cd src/ocr-service
uvicorn main:app --host 0.0.0.0 --port 8000

# Cách 3 — chạy với env var tuỳ chỉnh
OCR_DPI=300 OCR_CONFIDENCE_THRESHOLD=0.7 python main.py
```

> **Lần khởi động đầu tiên:** PaddleOCR tải model (~30s). Các lần sau model đã cache.

---

## Biến môi trường

| Biến | Mặc định | Mô tả |
|------|----------|-------|
| `OCR_ENGINE` | `paddle` | Backend OCR (`paddle` hoặc `trocr`) |
| `OCR_DPI` | `200` | DPI khi convert PDF → ảnh |
| `OCR_CONFIDENCE_THRESHOLD` | `0.5` | Ngưỡng confidence tối thiểu để giữ một dòng text |

---

## Swagger UI

Sau khi service chạy, truy cập `http://localhost:8000/docs` để xem và thử nghiệm API trực tiếp.

---

## Endpoints nhanh

| Method | Path | Mô tả |
|--------|------|-------|
| `GET` | `/health` | Kiểm tra service và engine đang chạy |
| `POST` | `/extract` | OCR → trả toàn bộ text thuần |
| `POST` | `/extract-structured` | OCR → trả text + metadata văn bản hành chính |

---

## Tài liệu API chi tiết

### `GET /health`

Kiểm tra trạng thái hoạt động của service.

**Không có tham số đầu vào.**

**Response `200 OK`:**
```json
{
  "status": "ok",
  "engine": "paddle",
  "version": "0.1.0"
}
```

| Field | Kiểu | Mô tả |
|-------|------|-------|
| `status` | string | Luôn là `"ok"` khi service sẵn sàng |
| `engine` | string | Tên engine đang dùng (`paddle` hoặc `trocr`) |
| `version` | string | Phiên bản service |

---

### `POST /extract`

Chạy OCR và trả về toàn bộ text thô từ file đầu vào.

**Request — `multipart/form-data`:**

| Tham số | Vị trí | Bắt buộc | Mô tả |
|---------|--------|----------|-------|
| `file` | body (form-data) | ✅ | File cần OCR — PDF, JPEG, PNG |
| `dpi` | query | ❌ | DPI convert PDF → ảnh. Mặc định: `200`, min: `72`, max: `600` |
| `confidence_threshold` | query | ❌ | Ngưỡng confidence (0.0–1.0). Dòng thấp hơn ngưỡng bị loại. Mặc định: `0.5` |

**Response `200 OK`:**
```json
{
  "text": "CHÍNH PHỦ\n123/NQ-CP\nNgày 06 tháng 05 năm 2026...",
  "confidence": 0.9183,
  "page_count": 4,
  "filtered_count": 3,
  "pages": [
    {
      "page_num": 1,
      "text": "CHÍNH PHỦ\n123/NQ-CP",
      "confidence": 0.9312,
      "line_count": 38
    }
  ]
}
```

| Field | Kiểu | Mô tả |
|-------|------|-------|
| `text` | string | Toàn bộ text ghép từ tất cả trang |
| `confidence` | float | Confidence trung bình có trọng số theo số dòng |
| `page_count` | int | Số trang đã xử lý |
| `filtered_count` | int | Tổng số dòng bị loại do confidence thấp hơn ngưỡng |
| `pages` | array | Chi tiết từng trang (xem bên dưới) |
| `pages[].page_num` | int | Số thứ tự trang (bắt đầu từ 1) |
| `pages[].text` | string | Text của trang đó |
| `pages[].confidence` | float | Confidence trung bình của trang |
| `pages[].line_count` | int | Số dòng text sau khi lọc |

**Lỗi:**

| Status | Nguyên nhân |
|--------|-------------|
| `400` | File rỗng hoặc PDF không đọc được |
| `422` | Định dạng file không được hỗ trợ (chỉ nhận `.pdf`, `.jpg`, `.jpeg`, `.png`) |

**Ví dụ curl:**
```bash
curl -X POST http://localhost:8000/extract \
  -F "file=@document.pdf" \
  -F "dpi=300"
```

---

### `POST /extract-structured`

Chạy OCR và trích xuất thêm metadata có cấu trúc từ văn bản hành chính tiếng Việt.

**Request — `multipart/form-data`:** _(giống `/extract`)_

| Tham số | Vị trí | Bắt buộc | Mô tả |
|---------|--------|----------|-------|
| `file` | body (form-data) | ✅ | File cần OCR — PDF, JPEG, PNG |
| `dpi` | query | ❌ | DPI convert PDF → ảnh. Mặc định: `200` |
| `confidence_threshold` | query | ❌ | Ngưỡng confidence. Mặc định: `0.5` |

**Response `200 OK`:**
```json
{
  "raw_text": "CHÍNH PHỦ\n39/2022/ND-CP\n...",
  "confidence": 0.9183,
  "page_count": 4,
  "metadata": {
    "so_van_ban": "39/2022/ND-CP",
    "ngay_ky": "06/05/2026",
    "co_quan_ban_hanh": "CHÍNH PHỦ",
    "nguoi_ky": "Nguyễn Văn A",
    "trich_yeu": "Chính sách về nuôi con nuôi",
    "loai_van_ban": "Nghị định"
  },
  "extraction_quality": {
    "fields_found": 5,
    "fields_total": 6
  }
}
```

| Field | Kiểu | Mô tả |
|-------|------|-------|
| `raw_text` | string | Toàn bộ text OCR thô |
| `confidence` | float | Confidence trung bình toàn tài liệu |
| `page_count` | int | Số trang đã xử lý |
| `metadata.so_van_ban` | string \| null | Số ký hiệu văn bản (ví dụ: `123/NQ-CP`) |
| `metadata.ngay_ky` | string \| null | Ngày ký định dạng `DD/MM/YYYY` |
| `metadata.co_quan_ban_hanh` | string \| null | Cơ quan ban hành |
| `metadata.nguoi_ky` | string \| null | Người ký (sau TM. / KT.) |
| `metadata.trich_yeu` | string \| null | Trích yếu nội dung (sau V/v hoặc Về việc) |
| `metadata.loai_van_ban` | string \| null | Loại văn bản (Nghị quyết, Thông tư, Quyết định...) |
| `extraction_quality.fields_found` | int | Số trường trích xuất được |
| `extraction_quality.fields_total` | int | Tổng số trường (luôn là `6`) |

> Các trường không tìm thấy sẽ trả về `null`, không gây lỗi.

**Lỗi:** Giống `/extract`.

**Ví dụ curl:**
```bash
curl -X POST http://localhost:8000/extract-structured \
  -F "file=@van-ban-hanh-chinh.pdf"
```

---

## Module pdf2image (CLI độc lập)

Module `converters/pdf2image.py` có thể dùng độc lập để convert PDF sang ảnh:

```bash
cd src/ocr-service
python -m converters.pdf2image path/to/file.pdf --output-dir ./output --dpi 200
```

Output: `page_001.png`, `page_002.png`, ... trong thư mục chỉ định.
