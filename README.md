# sample-agent

Kho dự án dùng để nghiên cứu Agentic AI, thử nghiệm AI agent và phát triển mẫu MCP.

## Mục tiêu

- Tập trung một nơi cho mã nguồn, cấu hình MCP và tài liệu nghiên cứu.
- Giữ cấu trúc gọn để dễ mở rộng dần khi dự án có thêm agent hoặc use case mới.
- Ưu tiên bám sát nội dung đang có trong nhánh thay vì dựng sẵn quá nhiều thư mục rỗng.

## Cấu trúc thư mục

```text
sample-agent/
|-- .github/                   # Workflow CI/CD nếu cần tự động hóa sau này
|-- configs/
|   |-- mcp/                   # Các file cấu hình mẫu cho MCP
|-- data/
|   |-- raw/                   # Dữ liệu đầu vào gốc
|   |-- processed/             # Dữ liệu đã xử lý
|   |-- external/              # Dữ liệu lấy từ nguồn ngoài
|-- docs/
|   |-- research/              # Ghi chú, tổng quan, tài liệu nghiên cứu
|   |-- presentations/         # Slide và tài liệu thuyết trình
|   |-- specs/                 # Hướng dẫn, mô tả kỹ thuật, tài liệu đặc tả
|-- scripts/                   # Script hỗ trợ chạy thử, build, tiện ích
|-- src/
|   |-- experiment/            # Mã nguồn thử nghiệm, đánh giá công nghệ
|   |   |-- paddleocr/         # Thử nghiệm OCR engine (PaddleOCR)
|   |-- ocr-service/           # OCR HTTP API service (FastAPI + PaddleOCR)
|   |-- dms-engine/            # DMS HTTP API service (ASP.NET Core + EF Core + SQLite)
|-- tests/
|   |-- unit/                  # Kiểm thử đơn vị
|-- logs/                      # Log chạy cục bộ
`-- tmp/                       # File tạm, kết quả trung gian
```

## Ý nghĩa từng nhóm chính

- `src/`: nơi chứa mã nguồn đang chạy thực tế, bao gồm `ocr-service` (OCR HTTP API) và `dms-engine` (DMS HTTP API với ASP.NET Core).
- `src/experiment/`: nơi chứa các mã nguồn thử nghiệm, đánh giá công nghệ và prototype, bao gồm `paddleocr` (thử nghiệm OCR engine).
- `configs/mcp/`: nơi lưu các mẫu cấu hình để chạy MCP với các môi trường hoặc công cụ khác nhau.
- `docs/research/`: nơi lưu ghi chú nghiên cứu, tài liệu khảo sát và các ý tưởng đang phân tích.
- `docs/presentations/`: nơi lưu slide trình bày, bản xuất PDF và tài nguyên liên quan đến thuyết trình.
- `docs/specs/`: nơi lưu hướng dẫn kỹ thuật, tài liệu mô tả cách dùng hoặc đặc tả mẫu.
- `data/`: tách riêng dữ liệu thô, dữ liệu đã xử lý và dữ liệu ngoài để tránh lẫn với mã nguồn.
- `tests/unit/`: nơi đặt test cho các thành phần lõi khi dự án bắt đầu ổn định hơn.

## Nguyên tắc sử dụng

- Không lưu API key, token hoặc thông tin bí mật trong repository.
- Chỉ tạo thêm thư mục mới khi đã có nhu cầu thật sự, tránh quay lại cấu trúc quá rộng.
- Nếu dữ liệu hoặc file sinh ra bắt đầu lớn, nên chuyển sang Git LFS hoặc một kho lưu trữ riêng.
- Tài liệu nghiên cứu nên đặt trong `docs/research/`; hướng dẫn kỹ thuật nên đặt trong `docs/specs/`.

---

## Chạy OCR Service

OCR Service cung cấp HTTP API để nhận dạng văn bản từ PDF và hình ảnh.

```bash
# Cài đặt dependencies
pip install -r src/ocr-service/requirements.txt

# Khởi động service (port 8000)
cd src/ocr-service
python main.py
```

Sau khi chạy, Swagger UI có tại `http://localhost:8000/docs`.

**Các endpoint chính:**

| Method | Endpoint | Mô tả |
|--------|----------|-------|
| `GET` | `/health` | Kiểm tra trạng thái service |
| `POST` | `/extract` | OCR file PDF/ảnh → trả toàn bộ text |
| `POST` | `/extract-structured` | OCR + trích xuất metadata văn bản hành chính tiếng Việt |

**Ví dụ nhanh:**
```bash
# Health check
curl http://localhost:8000/health

# OCR một file PDF
curl -X POST http://localhost:8000/extract -F "file=@document.pdf"

# OCR + trích xuất metadata văn bản hành chính
curl -X POST http://localhost:8000/extract-structured -F "file=@van-ban.pdf"
```

Xem tài liệu đầy đủ tại [src/ocr-service/README.md](src/ocr-service/README.md).

---

## Chạy DMS Engine

DMS Engine là dịch vụ quản lý tài liệu chạy bằng ASP.NET Core Web API, dùng EF Core và SQLite để lưu trữ metadata + full-text search.

```bash
# Chạy local từ source
cd src/dms-engine
dotnet restore
dotnet run
```

Mặc định service chạy tại `http://localhost:8080` (nếu không set biến `PORT`).

**Các endpoint chính:**

| Method | Endpoint | Mô tả |
|--------|----------|-------|
| `GET` | `/health` | Kiểm tra trạng thái service |
| `POST` | `/api/documents` | Upload tài liệu và trigger OCR bất đồng bộ |
| `GET` | `/api/documents` | Danh sách tài liệu, filter theo `status`, `doc_type` |
| `GET` | `/api/documents/{id}` | Lấy chi tiết tài liệu |
| `PATCH` | `/api/documents/{id}` | Cập nhật metadata/status, hoặc trigger OCR lại |
| `DELETE` | `/api/documents/{id}` | Xóa tài liệu và file đã lưu |
| `GET` | `/api/documents/search?q=...` | Tìm kiếm full-text với SQLite FTS5 |

**Ví dụ nhanh:**
```bash
# Health check
curl http://localhost:8080/health

# Upload một file
curl -X POST http://localhost:8080/api/documents -F "file=@document.pdf" -F "doc_type=invoice"

# Tìm kiếm nội dung OCR
curl "http://localhost:8080/api/documents/search?q=hoa%20don"
```

Xem tài liệu đầy đủ tại [src/dms-engine/README.md](src/dms-engine/README.md).

---

## Triển khai với Docker Compose

```bash
# 1. Tạo file .env từ template
cp .env.example .env

# 2. Build image và khởi động stack
docker compose up --build -d

# 3. Kiểm tra service đã sẵn sàng
curl http://localhost:8090/health
curl http://localhost:8080/health
```

| Service | Host port | Mô tả |
|---------|-----------|-------|
| `ocr-service` | `8090` | OCR HTTP API |
| `dms-engine` | `8080` | DMS HTTP API (ASP.NET Core + EF Core + SQLite) |

> PaddleOCR tự động cache model weights vào Docker volume `paddleocr-models`, tránh download lại mỗi lần restart.

```bash
# Xem log service
docker compose logs -f ocr-service
docker compose logs -f dms-engine

# Dừng toàn bộ stack
docker compose down
```
