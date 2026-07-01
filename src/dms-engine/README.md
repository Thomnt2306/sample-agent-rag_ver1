
# DMS Engine

DMS Engine là dịch vụ HTTP API quản lý tài liệu cho bài toán Agentic AI Demo. Dịch vụ được phát triển bằng ASP.NET Core, sử dụng EF Core + SQLite để lưu metadata tài liệu, tích hợp OCR service qua HTTP.

## Công nghệ sử dụng

- ASP.NET Core Web API (.NET 9)
- Entity Framework Core (Code First)
- SQLite (có FTS5 cho tìm kiếm toàn văn)
- Serilog (ghi log có cấu trúc)
- Docker (triển khai local với docker-compose)

## Kiến trúc hoạt động

1. Client upload file qua `POST /api/documents`.
2. DMS Engine lưu file vào thư mục uploads và tạo bản ghi document (status `pending`).
3. Job OCR bất đồng bộ được kích hoạt qua `OcrService` (gọi OCR engine qua `OCR_ENGINE_URL`).
4. Kết quả OCR cập nhật vào SQLite (`extracted_text`, `confidence`, `entities`, `status`).
5. Client truy vấn danh sách, chi tiết, tìm kiếm full-text hoặc cập nhật metadata và tóm tắt.

## Cấu trúc lưu trữ dữ liệu

- SQLite DB: mặc định `DATA_DIR/dms.sqlite`
- Upload files: mặc định `DATA_DIR/uploads`
- Bảng chính: `documents`
- Chỉ mục full-text: `documents_fts` (SQLite FTS5)

## Biến môi trường

| Biến | Giá trị mặc định | Mô tả |
|---|---|---|
| `PORT` | `8080` | Cổng HTTP của DMS Engine |
| `OCR_ENGINE_URL` | `http://ocr-engine:8000` | Địa chỉ OCR service |
| `DATA_DIR` | `/app/data/dms` | Thư mục gốc lưu DB và uploads |
| `DB_PATH` | `${DATA_DIR}/dms.sqlite` | Đường dẫn file SQLite |
| `UPLOAD_DIR` | `${DATA_DIR}/uploads` | Thư mục lưu file tài liệu |

## Chạy local

```bash
cd src/dms-engine
dotnet restore
dotnet run
```

Kiểm tra trạng thái:

```bash
curl http://localhost:8080/health
```

## API chính

| Method | Endpoint | Mô tả |
|---|---|---|
| `GET` | `/health` | Kiểm tra trạng thái service |
| `POST` | `/api/documents` | Upload tài liệu mới, trigger OCR bất đồng bộ |
| `GET` | `/api/documents` | Danh sách tài liệu (`status`, `doc_type`, `limit`, `offset`) |
| `GET` | `/api/documents/{id}` | Chi tiết một tài liệu |
| `PATCH` | `/api/documents/{id}` | Cập nhật field (`doc_type`, `status`, `entities`, `metadata`, `extracted_text`, `summarized_text`) và có thể `trigger_ocr=true` |
| `DELETE` | `/api/documents/{id}` | Xoá tài liệu và file đã lưu |
| `GET` | `/api/documents/{id}/file` | Tải file gốc |
| `GET` | `/api/documents/search?q=...` | Tìm kiếm toàn văn trên nội dung OCR |

## Chạy bằng Docker Compose

Từ thư mục gốc repository:

```bash
docker compose up --build -d
curl http://localhost:3000/health
```

Trong docker-compose hiện tại:
- `dms-engine`: host port `3000` -> container port `8080`
- OCR service được truyền vào qua `OCR_ENGINE_URL=http://ocr-service:8000`

## Ghi chú

- DMS Engine không được viết bằng Python.
- OCR service và DMS Engine là 2 service độc lập; DMS chỉ gọi OCR qua HTTP để enrich nội dung tài liệu.
- Trường `summarized_text` lưu nội dung tóm tắt tài liệu do AI agent hoặc người dùng cung cấp. Có thể cập nhật qua API (`PATCH /api/documents/{id}`) hoặc trực tiếp trên giao diện web ở trang xem chi tiết tài liệu.
