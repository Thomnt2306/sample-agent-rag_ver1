# Thiết kế Hệ thống Quản lý, Biên mục và Tìm kiếm Tài liệu Lưu trữ (DMS Core)

**Tổ chức:** Cyber Eye — Beyond Your Eyes  
**Phiên bản:** 1.0  
**Ngày:** Tháng 5, 2026  
**Loại tài liệu:** Nghiên cứu & Thiết kế chức năng  

---

## 1. Tổng quan

Tài liệu này thiết kế lại lõi quản lý tài liệu của **dms-engine** nhằm:

1. Tuân thủ **Thông tư 02/2019/TT-BNV** — tiêu chuẩn dữ liệu đặc tả (metadata) tài liệu lưu trữ điện tử của Việt Nam.
2. Đưa ra mô hình **Danh mục Loại tài liệu** (Document Type Catalog) có thể quản lý.
3. Thiết kế **API tìm kiếm nâng cao** hỗ trợ lọc đa chiều và tìm kiếm ngữ nghĩa (semantic search).
4. Thiết kế **giao diện tìm kiếm** tích hợp keyword + bộ lọc.
5. Cập nhật **dms-mcp** để agent Chatbot có thể khai thác toàn bộ khả năng tìm kiếm và biên mục mới.

---

## 2. Phân tích hiện trạng

### 2.1 Cơ sở dữ liệu hiện tại

Bảng `documents` hiện có:

| Cột | Kiểu | Mô tả |
|-----|------|--------|
| `id` | TEXT PK | UUID |
| `filename` | TEXT | Tên file gốc |
| `file_path` | TEXT | Đường dẫn lưu trữ |
| `mime_type` | TEXT | Loại file |
| `doc_type` | TEXT | Loại tài liệu (chuỗi tự do, chưa có danh mục) |
| `status` | TEXT | pending / processing / completed / needs_review / failed |
| `extracted_text` | TEXT | Nội dung OCR |
| `confidence` | REAL | Điểm tin cậy OCR |
| `entities` | TEXT | JSON entities trích xuất |
| `metadata` | TEXT | JSON metadata tùy biến |
| `summarized_text` | TEXT | Tóm tắt AI |
| `created_at` | TEXT | ISO-8601 |
| `updated_at` | TEXT | ISO-8601 |

**Vấn đề:**
- `doc_type` là chuỗi tự do, không có danh mục kiểm soát → dữ liệu không nhất quán.
- Không có các trường metadata theo chuẩn TT 02/2019/TT-BNV.
- FTS5 chỉ index `extracted_text` — không index trích yếu, mã hồ sơ, số ký hiệu, cơ quan ban hành.
- Không có filter theo ngày ban hành, cơ quan ban hành, thời hạn lưu trữ.
- Giao diện chưa hỗ trợ biên mục metadata chuẩn.

---

## 3. Tiêu chuẩn dữ liệu đặc tả — Thông tư 02/2019/TT-BNV

Theo **Mục 3 — Dữ liệu đặc tả** của Thông tư 02/2019/TT-BNV, tài liệu lưu trữ điện tử phải có các trường metadata sau:

### 3.1 Các trường bắt buộc

| Trường đặc tả | Tên kỹ thuật | Ví dụ | Ghi chú |
|---------------|--------------|-------|---------|
| Mã hồ sơ | `dossier_code` | `H41.05.0001` | Mã định danh hồ sơ chứa tài liệu |
| Mã tài liệu | `document_code` | `H41.05.0001.HS.0000001` | Mã định danh duy nhất tài liệu trong hồ sơ |
| Loại tài liệu | `doc_type` (code) | `nghi_quyet` | FK theo `code` tới bảng `document_types` |
| Số và ký hiệu | `doc_number` | `05/2025/TT-BNV` | Số hiệu văn bản — **bắt buộc khi tạo mới** |
| Ngày ban hành | `issued_date` | `2025-03-15` | ISO date |
| Tên cơ quan ban hành | `issuing_org` | `Bộ Nội vụ` | Tên cơ quan |
| Trích yếu nội dung | `subject` | "Quy định tiêu chuẩn..." | Mô tả ngắn nội dung |
| Thời hạn lưu trữ | `retention_period` | `permanent` | Enum: 10y, 20y, 50y, permanent |

### 3.2 Bảng mã thời hạn lưu trữ

| Mã | Nhãn hiển thị |
|----|--------------|
| `10y` | 10 năm |
| `20y` | 20 năm |
| `50y` | 50 năm |
| `permanent` | Vĩnh viễn |

---

## 4. Thiết kế Danh mục Loại tài liệu

### 4.1 Nguyên tắc thiết kế

- Cột `doc_type` (TEXT) đã tồn tại — được **nâng cấp** thành FK logic tới `document_types.code` (không thêm cột `doc_type_id` UUID riêng).
- Filter và liên kết giữa `documents` và `document_types` đều dùng `code` (e.g., `nghi_quyet`) — dễ đọc, không cần join để resolve ID.
- Admin (`SystemAdmin`) có thể thêm, sửa, vô hiệu hóa loại trong danh mục qua REST API và Razor Pages.
- Loại tài liệu không thể bị xóa khi còn tài liệu đang tham chiếu (soft-delete hoặc kiểm tra referential integrity).

### 4.2 Schema bảng `document_types`

```sql
CREATE TABLE document_types (
    id          TEXT PRIMARY KEY,  -- UUID v4
    code        TEXT NOT NULL UNIQUE,  -- e.g. "nghi_quyet"
    name        TEXT NOT NULL,         -- e.g. "Nghị quyết"
    description TEXT,
    is_active   INTEGER NOT NULL DEFAULT 1,  -- 0 = soft deleted
    created_at  TEXT NOT NULL,
    updated_at  TEXT NOT NULL
);
```

**Dữ liệu seed mặc định:**

| code | name |
|------|------|
| `nghi_quyet` | Nghị quyết |
| `quyet_dinh` | Quyết định |
| `thong_bao` | Thông báo |
| `chi_thi` | Chỉ thị |
| `cong_van` | Công văn |
| `bao_cao` | Báo cáo |
| `to_trinh` | Tờ trình |
| `bien_ban` | Biên bản |
| `hop_dong` | Hợp đồng |
| `khac` | Khác |

### 4.3 API Quản lý Danh mục

| Method | Endpoint | Auth | Mô tả |
|--------|----------|------|-------|
| `GET` | `/api/document-types` | `SystemAdmin` | Liệt kê tất cả (kể cả inactive) |
| `GET` | `/api/document-types/active` | Public (AllowAnonymous) | Chỉ loại đang active — dùng cho dropdown và MCP tools |
| `POST` | `/api/document-types` | `SystemAdmin` | Tạo mới |
| `PUT` | `/api/document-types/{id}` | `SystemAdmin` | Cập nhật name/description |
| `DELETE` | `/api/document-types/{id}` | `SystemAdmin` | Soft delete (is_active = 0) |

> **Lưu ý:** `GET /api/document-types/active` là **public** (không cần auth) để MCP tools và frontend có thể load danh mục mà không cần access token.

---

## 5. Thiết kế Schema Metadata Mở rộng

### 5.1 Migration chiến lược

Chỉ thêm các cột mới vào bảng `documents` (additive migration, không drop cột cũ).
Cột `doc_type` (đã tồn tại) được giữ nguyên — nay lưu `code` của loại tài liệu (e.g., `"nghi_quyet"`) thay vì chuỗi tự do:

```sql
ALTER TABLE documents ADD COLUMN dossier_code TEXT;           -- Mã hồ sơ
ALTER TABLE documents ADD COLUMN document_code TEXT UNIQUE;   -- Mã tài liệu (nếu có)
ALTER TABLE documents ADD COLUMN doc_number TEXT;             -- Số và ký hiệu
ALTER TABLE documents ADD COLUMN issued_date TEXT;            -- Ngày ban hành (ISO date)
ALTER TABLE documents ADD COLUMN issuing_org TEXT;            -- Tên cơ quan ban hành
ALTER TABLE documents ADD COLUMN subject TEXT;                -- Trích yếu nội dung
ALTER TABLE documents ADD COLUMN retention_period TEXT;       -- 10y | 20y | 50y | permanent
-- Không thêm doc_type_id: cột doc_type hiện có được dùng lưu code
```

> **Thiết kế liên kết:** `documents.doc_type` lưu giá trị `code` (e.g., `"nghi_quyet"`) tham chiếu tới `document_types.code`. Việc dùng `code` thay vì `id` UUID đơn giản hoá filter API, không cần join để resolve tên, và giữ backward compat với dms-mcp hiện tại (vốn đã dùng `doc_type="nghi_quyet"`).

### 5.2 EF Core Entity cập nhật

```csharp
// Các cột mới thêm vào Document entity
[Column("dossier_code")]
public string? DossierCode { get; set; }

[Column("document_code")]
public string? DocumentCode { get; set; }

[Column("doc_number")]
public string? DocNumber { get; set; }

[Column("issued_date")]
public string? IssuedDate { get; set; }          // "YYYY-MM-DD"

[Column("issuing_org")]
public string? IssuingOrg { get; set; }

[Column("subject")]
public string? Subject { get; set; }

[Column("retention_period")]
public string? RetentionPeriod { get; set; }     // "10y" | "20y" | "50y" | "permanent"

// doc_type (cột cũ đã có) lưu code của DocumentType — không thêm cột doc_type_id
// Navigation property được resolve qua code:
[NotMapped]
public DocumentType? DocTypeInfo { get; set; }   // Điền từ JOIN trong repository
```

---

## 6. Thiết kế API Tìm kiếm Nâng cao

### 6.1 Endpoint

```
GET /api/documents/search
```

### 6.2 Tham số tìm kiếm

| Tham số | Kiểu | Mô tả |
|---------|------|-------|
| `q` | string | Keyword tìm kiếm tự do |
| `doc_type` | string | Lọc theo loại tài liệu (**code**, e.g., `nghi_quyet`) |
| `issuing_org` | string | Lọc theo cơ quan ban hành (partial match) |
| `retention_period` | string | Lọc theo thời hạn lưu trữ (`10y`, `20y`, `50y`, `permanent`) |
| `issued_from` | date | Lọc ngày ban hành từ ngày (ISO date, inclusive) |
| `issued_to` | date | Lọc ngày ban hành đến ngày (ISO date, inclusive) |
| `status` | string | Lọc theo trạng thái xử lý |
| `limit` | int | Số kết quả (default 20, max 100) |
| `offset` | int | Phân trang |
| `search_mode` | string | `keyword` (default) hoặc `semantic` |

### 6.3 Phạm vi keyword search

Khi `search_mode=keyword`, từ khóa `q` được tìm kiếm trong các trường:
- `subject` (trích yếu nội dung) — **FTS5**
- `dossier_code` (mã hồ sơ) — **LIKE**
- `document_code` (mã tài liệu) — **LIKE**
- `doc_number` (số ký hiệu) — **LIKE**
- `extracted_text` (nội dung OCR) — **FTS5**

### 6.4 Phạm vi semantic search

Khi `search_mode=semantic`, các trường được encode thành vector embedding:
- `subject` — ưu tiên cao
- `issuing_org` — ưu tiên trung bình
- `extracted_text` — ưu tiên thấp (nếu có)

> **Xem Mục 9** về chiến lược triển khai semantic search.

### 6.5 Thiết kế SQL (keyword mode)

```sql
-- Bước 1: FTS5 match trên các text fields
WITH fts_results AS (
    SELECT d.id, snippet(documents_fts, -1, '<b>', '</b>', '…', 20) AS snippet
    FROM documents d
    JOIN documents_fts f ON d.rowid = f.rowid
    WHERE documents_fts MATCH @query
),
-- Bước 2: LIKE match trên các code fields
code_results AS (
    SELECT id, NULL AS snippet
    FROM documents
    WHERE dossier_code LIKE @like_query
       OR document_code LIKE @like_query
       OR doc_number LIKE @like_query
),
-- Bước 3: UNION và apply filters
combined AS (
    SELECT id, snippet FROM fts_results
    UNION SELECT id, snippet FROM code_results
)
SELECT d.*, c.snippet, dt.name AS doc_type_name
FROM documents d
JOIN combined c ON d.id = c.id
LEFT JOIN document_types dt ON d.doc_type = dt.code
WHERE 1=1
  AND (@doc_type IS NULL OR d.doc_type = @doc_type)
  AND (@issuing_org IS NULL OR d.issuing_org LIKE '%' || @issuing_org || '%')
  AND (@retention_period IS NULL OR d.retention_period = @retention_period)
  AND (@issued_from IS NULL OR d.issued_date >= @issued_from)
  AND (@issued_to IS NULL OR d.issued_date <= @issued_to)
  AND (@status IS NULL OR d.status = @status)
ORDER BY d.issued_date DESC NULLS LAST, d.created_at DESC
LIMIT @limit OFFSET @offset;
```

### 6.6 Response format

```json
{
  "results": [
    {
      "id": "uuid",
      "filename": "123-nqcp.pdf",
      "dossier_code": "H41.05.0001",
      "document_code": "H41.05.0001.HS.0000001",
      "doc_type": "nghi_quyet",
      "doc_type_name": "Nghị quyết",
      "doc_number": "05/2025/NQ-HĐND",
      "issued_date": "2025-03-15",
      "issuing_org": "Hội đồng Nhân dân",
      "subject": "Quy định về tiêu chuẩn chức danh...",
      "retention_period": "permanent",
      "status": "completed",
      "confidence": 0.92,
      "snippet": "…nội dung trích dẫn có <b>từ khóa</b> tìm kiếm…"
    }
  ],
  "total": 42,
  "limit": 20,
  "offset": 0,
  "search_mode": "keyword"
}
```

---

## 6b. API Tạo và Cập nhật Tài liệu với Metadata

### 6b.1 Tạo tài liệu mới (không yêu cầu file)

```
POST /api/documents/register
Content-Type: application/json
```

Chỏ cho phép tạo một bản ghi tài liệu với metadata trước, file có thể được đính kèm sau. Trường **duy nhất bắt buộc** là `doc_number` (số ký hiệu văn bản).

**Request body:**
```json
{
  "doc_number": "05/2025/NQ-HĐND",        // bắt buộc
  "doc_type": "nghi_quyet",               // tùy chọn (code)
  "subject": "Quy định về tiêu chuẩn...",  // tùy chọn
  "issued_date": "2025-03-15",            // tùy chọn
  "issuing_org": "UBND tỉnh",             // tùy chọn
  "dossier_code": "H41.05.0001",          // tùy chọn
  "document_code": "H41.05.0001.HS.0000001", // tùy chọn
  "retention_period": "permanent"          // tùy chọn
}
```

**Response:** `201 Created` với record tài liệu mới, `status = "pending"`, `file_path = null`.

> **Lưu ý:** Endpoint hiện có `POST /api/documents` (upload file + doc_type) vẫn giữ nguyên. `/api/documents/register` là path riêng để tài liệu không có file.

### 6b.2 Cập nhật metadata tài liệu (PUT)

```
PUT /api/documents/{id}/metadata
Content-Type: application/json
```

Cập nhật đầy đủ các trường metadata TT02/2019. Khác với `PATCH` (tùy chọn thiếu có nghĩa là giữ nguyên), PUT này đánh dấu rõ hơn ý định cập nhật đồng loạt metadata biên mục. Validation giống PATCH.

---


### 7.1 Cập nhật virtual table

FTS5 cần index thêm các trường metadata mới:

```sql
-- Drop & recreate (hoặc rebuild) documents_fts virtual table
CREATE VIRTUAL TABLE documents_fts USING fts5(
    id UNINDEXED,
    subject,             -- trích yếu
    issuing_org,         -- cơ quan ban hành (keyword search)
    extracted_text,      -- nội dung OCR
    summarized_text,     -- tóm tắt AI
    content='documents',
    content_rowid='rowid',
    tokenize='unicode61 remove_diacritics 0'
);
```

> **`remove_diacritics 0`**: Giữ nguyên dấu tiếng Việt trong index — quan trọng để tìm kiếm chính xác. Với `remove_diacritics 1`, "nghị quyết" sẽ không match "nghi quyet".

### 7.2 Cập nhật trigger sync

```sql
CREATE TRIGGER documents_fts_insert AFTER INSERT ON documents BEGIN
    INSERT INTO documents_fts(rowid, id, subject, issuing_org, extracted_text, summarized_text)
    VALUES (new.rowid, new.id, new.subject, new.issuing_org, new.extracted_text, new.summarized_text);
END;

CREATE TRIGGER documents_fts_update
AFTER UPDATE OF subject, issuing_org, extracted_text, summarized_text ON documents BEGIN
    INSERT INTO documents_fts(documents_fts, rowid, id, subject, issuing_org, extracted_text, summarized_text)
    VALUES ('delete', old.rowid, old.id, old.subject, old.issuing_org, old.extracted_text, old.summarized_text);
    INSERT INTO documents_fts(rowid, id, subject, issuing_org, extracted_text, summarized_text)
    VALUES (new.rowid, new.id, new.subject, new.issuing_org, new.extracted_text, new.summarized_text);
END;
```

---

## 8. Thiết kế Giao diện Tìm kiếm (Search GUI)

### 8.1 Layout trang tìm kiếm

```
┌─────────────────────────────────────────────────────────────────────┐
│  🔍  TÌM KIẾM TÀI LIỆU                                              │
├─────────────────────────────────────────────────────────────────────┤
│  ┌───────────────────────────────────────────────────────┐  [Tìm]  │
│  │  Nhập từ khóa: trích yếu, mã hồ sơ, số ký hiệu...    │         │
│  └───────────────────────────────────────────────────────┘         │
│                                                                      │
│  Bộ lọc:                                                             │
│  ┌──────────────────┐ ┌────────────────┐ ┌──────────────────────┐  │
│  │ Loại văn bản ▾   │ │ Thời hạn lưu ▾ │ │ Cơ quan ban hành     │  │
│  │ (tất cả)         │ │ (tất cả)       │ │ [nhập text]          │  │
│  └──────────────────┘ └────────────────┘ └──────────────────────┘  │
│  ┌────────────────────────────────────┐   ┌───────────────────────┐ │
│  │ Ngày ban hành:  Từ [____]  Đến [____] │ │ Chế độ: ○ Từ khóa   │ │
│  └────────────────────────────────────┘   │            ○ Ngữ nghĩa│ │
│                                           └───────────────────────┘ │
├─────────────────────────────────────────────────────────────────────┤
│  Kết quả: 42 tài liệu  (trang 1/3)                                  │
├──────┬────────────┬──────────────┬─────────────┬────────┬──────────┤
│ Mã TL│ Trích yếu  │ Loại         │ Cơ quan     │ Ngày   │ Thao tác │
├──────┼────────────┼──────────────┼─────────────┼────────┼──────────┤
│ H41..│ Quy định..│ Nghị quyết   │ HĐND tỉnh   │2025-03 │ Xem      │
│      │ ...từ khóa│              │             │        │          │
└──────┴────────────┴──────────────┴─────────────┴────────┴──────────┘
│  [← Trước]                    Trang 1 / 3              [Tiếp →]    │
└─────────────────────────────────────────────────────────────────────┘
```

### 8.2 Components

- **Thanh tìm kiếm**: Input text, submit on Enter hoặc nút Tìm, placeholder tiếng Việt.
- **Dropdown Loại văn bản**: Load từ `GET /api/document-types/active` — hiển thị tên, value là id.
- **Dropdown Thời hạn lưu trữ**: Static options: "Tất cả", "10 năm", "20 năm", "50 năm", "Vĩnh viễn".
- **Input Cơ quan ban hành**: Text input, tìm kiếm partial match.
- **Date range**: Hai input `date` (Từ ngày / Đến ngày).
- **Radio Chế độ tìm kiếm**: "Từ khóa" (default) / "Ngữ nghĩa" (semantic) — hiển thị khi semantic search được bật.
- **Bảng kết quả**: Hiển thị `document_code`, `subject` (với highlight từ khóa), `doc_type.name`, `issuing_org`, `issued_date`, link Xem chi tiết.
- **Phân trang**: Previous / Next với hiển thị trang hiện tại.

### 8.3 Trang Biên mục chi tiết (View/Edit)

Bổ sung section "Thông tin lưu trữ" vào trang `/view/{id}`:

```
┌──────────────────────────────────────────────────────────────────┐
│  📋  THÔNG TIN LƯU TRỮ                              [Sửa / Lưu]  │
├──────────────────────────────────────────────────────────────────┤
│  Mã hồ sơ:            [H41.05.0001              ]               │
│  Mã tài liệu:         [H41.05.0001.HS.0000001   ]               │
│  Loại tài liệu:       [▾ Nghị quyết             ]               │
│  Số và ký hiệu:       [05/2025/NQ-HĐND          ]               │
│  Ngày ban hành:       [2025-03-15               ]               │
│  Cơ quan ban hành:    [Hội đồng Nhân dân        ]               │
│  Trích yếu nội dung:  [Quy định về tiêu chuẩn...]               │
│  Thời hạn lưu trữ:    [▾ Vĩnh viễn             ]               │
└──────────────────────────────────────────────────────────────────┘
```

- Inline edit: click [Sửa] → chuyển sang form mode → [Lưu] hoặc [Hủy].
- Dropdown Loại tài liệu load từ API `/api/document-types/active`.
- Dropdown Thời hạn lưu trữ: static enum (10y/20y/50y/permanent).
- PATCH tới `/api/documents/{id}` với các trường metadata mới.

### 8.4 Upload file và trigger OCR trong trang sửa

Khi tài liệu **chưa có file** (tào qua `/register` hoặc file bị xóa):

```
┌──────────────────────────────────────────────────────────────────┐
│  📤  ĐÍNH KÈM FILE TÀI LIỆU                                      │
├──────────────────────────────────────────────────────────────────┤
│  Chưa có file nào. Chọn file để đính kèm:                        │
│  [ Chọn file... ]  (.pdf, .jpg, .png)    [Upload và OCR ▶] │
└──────────────────────────────────────────────────────────────────┘
```

Khi tài liệu đã có file nhưng OCR thất bại (`status=failed`) hoặc cần OCR lại:

```
┌──────────────────────────────────────────────────────────────────┐
│  ⚠ OCR đã thất bại hoặc chưa có kết quả.                     │
│                       [Chạy lại OCR ↺]                        │
└──────────────────────────────────────────────────────────────────┘
```

**Hành vi:**
- **Upload file**: `POST /api/documents/{id}/file` (multipart) → lưu file, cập nhật `file_path`, tự động trigger OCR (set `status = "processing"`).
- **Re-run OCR**: `PATCH /api/documents/{id}` với `{ "trigger_ocr": true }` (endpoint đã tồn tại) → rố status = "processing", queue OCR job.
- Nút "Chạy lại OCR" hiển thị khi: `status = "failed"` hoặc `status = "completed"` (cho phép re-run).
- Upload lại file cũng được phép nếu tài liệu đã có file trước (thay thế file cũ).

---

## 9. Thiết kế Semantic Search

### 9.1 Lý do cần semantic search

Tìm kiếm keyword (FTS5) không hiệu quả khi:
- Người dùng nhập: *"văn bản về chính sách thuế"* nhưng tài liệu dùng từ *"quy định thu ngân sách"*.
- Viết tắt: *"UBND"* vs *"Ủy ban Nhân dân"*.
- Cách nói khác nhau cùng một nghĩa trong ngữ cảnh hành chính.

Các trường cần semantic search: **`subject`** (trích yếu) và **`issuing_org`** (cơ quan ban hành).

### 9.2 Chiến lược triển khai (Phân kỳ)

#### Phase 1 (Ngắn hạn) — SQLite + Embedding offline

```
Luồng indexing:
Document save/update → OCR Service sinh embedding cho [subject + issuing_org]
                     → Lưu vector vào bảng document_embeddings (BLOB float32)

Luồng tìm kiếm:
Query → OCR/Embedding Service sinh vector → Cosine similarity với document_embeddings
      → Top-K results → Re-rank kết hợp với filter SQL
```

Bảng phụ:
```sql
CREATE TABLE document_embeddings (
    document_id  TEXT PRIMARY KEY REFERENCES documents(id),
    embedding    BLOB NOT NULL,     -- float32 array, e.g. 384 dims
    model_name   TEXT NOT NULL,     -- "multilingual-e5-small"
    indexed_at   TEXT NOT NULL
);
```

**Model khuyến nghị cho tiếng Việt:**
- `sentence-transformers/paraphrase-multilingual-MiniLM-L12-v2` (384 dims, nhẹ)
- `intfloat/multilingual-e5-small` (384 dims, tốt hơn cho Việt)
- `VoVanPhuc/sup-SimCSE-VietNamese-phobert-base` (768 dims, tốt nhất cho tiếng Việt thuần)

#### Phase 2 (Trung hạn) — SQLite-vec extension

SQLite-vec (https://github.com/asg017/sqlite-vec) là extension C cho SQLite hỗ trợ vector search (cosine, L2) trực tiếp trong SQL:

```sql
CREATE VIRTUAL TABLE document_vec USING vec0(
    embedding float[384]
);

-- Tìm kiếm top 10 gần nhất
SELECT d.id, d.subject, vec_distance_cosine(v.embedding, @query_vec) AS score
FROM document_vec v
JOIN documents d ON d.id = v.document_id  
ORDER BY score
LIMIT 10;
```

#### Phase 3 (Dài hạn) — Dedicated vector store

Khi số lượng tài liệu > 100K, xem xét chuyển sang:
- **ChromaDB** (embedded, Python-friendly)
- **Qdrant** (dedicated service, high performance)
- **Milvus** (enterprise scale)

### 9.3 API mode kích hoạt

Endpoint search nhận `search_mode=semantic`:
```
GET /api/documents/search?q=văn bản về chính sách thuế&search_mode=semantic
```

API trả về kết quả có thêm trường `semantic_score` trong mỗi item.

---

## 10. Thiết kế MCP Tools Cập nhật

### 10.1 Cập nhật tool `list_pending_documents`

Thêm filter mới:
```python
def list_pending_documents(
    ctx: Context,
    doc_type: str | None = None,      # Lọc theo code (nghi_quyet, quyet_dinh,...)
    issuing_org: str | None = None,
    retention_period: str | None = None,
    issued_from: str | None = None,   # "YYYY-MM-DD"
    issued_to: str | None = None,
    ...
)
```

### 10.2 Tool mới: `search_documents`

```python
def search_documents(
    ctx: Context,
    q: str,
    doc_type: str | None = None,      # Mã code (không phải UUID)
    issuing_org: str | None = None,
    retention_period: str | None = None,
    issued_from: str | None = None,
    issued_to: str | None = None,
    search_mode: str = "keyword",  # "keyword" | "semantic"
    limit: int = 10,
    offset: int = 0,
) -> dict:
    """Tìm kiếm tài liệu theo từ khóa và bộ lọc metadata TT02/2019.
    
    Dùng tool này khi người dùng muốn tìm tài liệu theo trích yếu,
    mã hồ sơ, số ký hiệu, hoặc lọc theo loại tài liệu (dùng code),
    cơ quan ban hành, thời hạn lưu trữ, khoảng ngày ban hành.
    Gọi list_document_types() trước để biết các code hợp lệ.
    """
```

### 10.3 Tool mới: `list_document_types`

```python
def list_document_types(ctx: Context) -> dict:
    """Lấy danh mục các loại tài liệu để agent sử dụng trong filter và biên mục."""
```

### 10.4 Tool cập nhật: `update_document_metadata`

```python
def update_document_metadata(
    ctx: Context,
    document_id: str,
    doc_type: str | None = None,      # Mã code của loại tài liệu
    dossier_code: str | None = None,
    document_code: str | None = None,
    doc_number: str | None = None,
    issued_date: str | None = None,
    issuing_org: str | None = None,
    subject: str | None = None,
    retention_period: str | None = None,
) -> dict:
    """Cập nhật thông tin biên mục chuẩn TT02/2019 cho tài liệu."""
```

---

## 11. Tác động hệ thống

### 11.1 dms-engine

| Thành phần | Thay đổi |
|-----------|---------|
| `Data/Document.cs` | Thêm 7 cột metadata mới (không có doc_type_id; `doc_type` cũ dùng lưu code FK) |
| `Data/DocumentType.cs` | Tạo mới entity |
| `Data/DmsDbContext.cs` | Thêm `DbSet<DocumentType>` |
| `Data/DocumentRepository.cs` | Mở rộng `SearchDocuments` với filters; thêm `DocumentTypeRepository` |
| `Controllers/DocumentsController.cs` | Cập nhật `Search`, `List`, `Patch`; thêm `Register` và `UploadFile` endpoints |
| `Controllers/DocumentTypesController.cs` | Tạo mới CRUD API cho danh mục |
| `Migrations/` | Thêm migration mới (additive) |
| `Pages/Search.cshtml` | Redesign với filters |
| `Pages/View.cshtml` | Thêm section biên mục + upload file + nút OCR |
| `Pages/DocumentTypes/` | Razor Pages CRUD cho admin |

### 11.2 dms-mcp

| Thành phần | Thay đổi |
|-----------|---------|
| `client.py` | Thêm hàm `search_documents()`, `list_document_types()` |
| `tools/documents.py` | Thêm `search_documents`, `list_document_types`; cập nhật `list_pending_documents`, `update_document_metadata` |

### 11.3 Migration Safety

- Migration mới là **additive** — chỉ thêm cột và bảng, không drop cột cũ.
- Cột `doc_type` (TEXT) giữ nguyên để backward compat; đánh dấu deprecated.
- Dữ liệu hiện có không bị ảnh hưởng (các cột mới nullable).

---

## 12. Cân nhắc kỹ thuật

### 12.1 Validation

- `retention_period`: validate enum `["10y", "20y", "50y", "permanent"]`.
- `issued_date`: validate ISO date format `YYYY-MM-DD`.
- `doc_type_id`: validate FK tồn tại trong `document_types` và `is_active = 1`.
- `document_code`: nếu có giá trị, phải unique trong bảng.

### 12.2 Indexing SQL

```sql
CREATE INDEX idx_documents_doc_type_id ON documents(doc_type_id);
CREATE INDEX idx_documents_issued_date ON documents(issued_date);
CREATE INDEX idx_documents_issuing_org ON documents(issuing_org);
CREATE INDEX idx_documents_retention_period ON documents(retention_period);
CREATE INDEX idx_documents_dossier_code ON documents(dossier_code);
```

### 12.3 Security

- Chỉ `DocumentManager` và `SystemAdmin` mới có quyền PATCH metadata tài liệu.
- Chỉ `SystemAdmin` có quyền CRUD `document_types`.
- `Viewer` chỉ được đọc.
- Validate `doc_type_id` là active trước khi assign để tránh orphaned references.

---

## 13. Phân kỳ triển khai

| Phase | Nội dung | Ước tính |
|-------|---------|---------|
| **Phase A** | Schema migration + DocumentType CRUD API + biên mục GUI | 3-4 ngày |
| **Phase B** | Enhanced search API + FTS5 mở rộng + Search GUI redesign | 2-3 ngày |
| **Phase C** | MCP tools cập nhật + chatbot tích hợp | 1-2 ngày |
| **Phase D** | Semantic search (embedding indexing + vector similarity) | 3-5 ngày |

---

## 14. Tài liệu tham khảo

- Thông tư 02/2019/TT-BNV — Quy định tiêu chuẩn dữ liệu thông tin đầu vào và yêu cầu bảo quản tài liệu lưu trữ điện tử
- SQLite FTS5 documentation: https://www.sqlite.org/fts5.html
- sqlite-vec: https://github.com/asg017/sqlite-vec
- multilingual-e5-small: https://huggingface.co/intfloat/multilingual-e5-small
- VoVanPhuc/sup-SimCSE-VietNamese-phobert-base: https://huggingface.co/VoVanPhuc/sup-SimCSE-VietNamese-phobert-base
