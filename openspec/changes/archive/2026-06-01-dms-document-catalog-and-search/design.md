## Context

**dms-engine** là ASP.NET Core 9 REST API + Razor Pages sử dụng SQLite qua EF Core. Hiện tại schema `documents` lưu metadata tối thiểu — `doc_type` là chuỗi tự do, không index trích yếu hay mã hồ sơ, tìm kiếm chỉ qua FTS5 trên `extracted_text`.

Yêu cầu tuân thủ **Thông tư 02/2019/TT-BNV** đòi hỏi 8 trường metadata chuẩn. Danh mục loại tài liệu cần được kiểm soát (có bảng riêng thay vì chuỗi tự do). Search API cần filter đa chiều. Giao diện cần form biên mục và bộ lọc tìm kiếm. Chatbot agent cần MCP tools tương ứng.

Thay đổi này **cross-cutting**: ảnh hưởng schema DB, EF Core model, repository, REST API, Razor Pages, và dms-mcp Python server.

## Goals / Non-Goals

**Goals:**
- Thêm 8 trường metadata TT02/2019 vào `documents` (migration additive, an toàn với dữ liệu cũ).
- Tạo bảng `document_types` và CRUD API để quản lý danh mục loại tài liệu.
- Mở rộng `GET /api/documents/search` hỗ trợ filter đa chiều + keyword search trên subject/codes.
- Cập nhật FTS5 index thêm `subject`, `issuing_org` với tokenizer giữ dấu tiếng Việt.
- Redesign trang Search với bộ lọc đầy đủ; bổ sung form biên mục trên trang View.
- Cập nhật dms-mcp với tools mới và cập nhật tools hiện có.
- Thiết kế semantic search và triển khai Phase D (embedding indexing + vector search).

**Non-Goals:**
- Không thay thế SQLite bằng PostgreSQL hay MySQL — SQLite đủ cho quy mô hiện tại.
- Không xây dựng real-time collaboration hay audit trail chi tiết.
- Không bỏ cột `doc_type` cũ trong migration này — giữ backward compat.
- Không tích hợp OCR tự động sinh metadata — biên mục vẫn là thủ công hoặc qua agent.
- Không xây dựng user-facing thống kê hay báo cáo nâng cao.
- Semantic search (Phase D) là optional — hệ thống hoạt động đầy đủ mà không có nó.

## Decisions

### Decision 1: Additive migration — giữ cột `doc_type` lưu code FK

**Quyết định:** Không thêm cột `doc_type_id` (UUID FK). Cột `doc_type` (đã có) được giữ nguyên và nâng cấp vai trò: lưu `code` của `DocumentType` (e.g., `"nghi_quyet"`).

**Lý do:** dms-mcp hiện tại filter theo `doc_type` string (e.g., `doc_type="nghi_quyet"`). Thêm `doc_type_id` UUID riêng sẽ phá vỡ backward compat và yêu cầu client cập nhật. Giữ `doc_type` = code là giải pháp đơn giản nhất: filter API `?doc_type=nghi_quyet` giữ nguyên, resolve tên qua JOIN `document_types.code = documents.doc_type`.

**Thay thế được xem xét:** Thêm `doc_type_id` UUID để theo chuẩn relational. Loại bỏ vì thêm complexity mà không có lợi rõ ràng — `code` đã đủ để uniquely identify loại tài liệu.

---

### Decision 2: DocumentType là bảng riêng, FK qua `code` (không phải UUID)

**Quyết định:** `document_types` là bảng SQLite với `code` là unique key. Bảng `documents` tham chiếu qua `doc_type` TEXT = `document_types.code`.

**Lý do:** Dùng `code` làm FK key (thay UUID) có nhiều ưu điểm:
1. Filter API gọn hơn: `?doc_type=nghi_quyet` (người dùng có thể đoán được) so với `?doc_type_id=a7c3f2e1-...`.
2. MCP agent có thể gọi `list_document_types` 1 lần để biết các code, rồi filter trực tiếp.
3. Response JSON không cần nested object — `doc_type: "nghi_quyet"` và `doc_type_name: "Nghị quyết"` đủ rõ ràng.
4. Bảng `document_types` có `is_active` (soft delete) nên admin vẫn quản lý được.

**Thay thế được xem xét:** FK theo UUID `id`. Loại bỏ vì không có lợi rõ ràng và phá vỡ backward compat.

---

### Decision 3: FTS5 tokenizer `unicode61 remove_diacritics 0`

**Quyết định:** Dùng `tokenize='unicode61 remove_diacritics 0'` cho FTS5 virtual table mới.

**Lý do:** `remove_diacritics 1` (default) xóa dấu khi index → "nghị quyết" được index thành "nghi quyet". Điều này gây miss khi người dùng gõ có dấu. Với `remove_diacritics 0`, dấu tiếng Việt được giữ nguyên → kết quả chính xác hơn. Downside: người dùng gõ không dấu sẽ không match văn bản có dấu — chấp nhận được, có thể xử lý ở application layer sau.

**Thay thế được xem xét:** ICU tokenizer (tốt hơn cho tiếng Việt nhưng không built-in SQLite). Loại bỏ vì dependency phức tạp.

---

### Decision 4: LIKE search cho code fields, FTS5 cho text fields

**Quyết định:** Keyword search dùng **FTS5 MATCH** cho `subject + issuing_org + extracted_text`; dùng **LIKE '%q%'** cho `dossier_code + document_code + doc_number`.

**Lý do:** Code fields có cấu trúc định danh (e.g., `H41.05.0001.HS.0000001`) — FTS5 tokenize sẽ split sai tại dấu chấm/gạch chéo. LIKE substring match phù hợp hơn cho partial code lookup. Text fields dài thì FTS5 nhanh hơn và hỗ trợ snippet highlight.

**Trade-off:** LIKE trên toàn bảng có thể chậm với 100K+ records. Mitigation: thêm SQL index trên các cột code.

---

### Decision 5: Semantic search dùng embedding bên ngoài SQLite (không sqlite-vec trong Phase A-C)

**Quyết định:** Phase A-C chỉ dùng keyword search. Phase D mới thêm semantic search qua bảng `document_embeddings` + Python cosine similarity.

**Lý do:** sqlite-vec là extension C cần compile riêng — thêm deployment complexity. Phase D có thể làm riêng sau khi core functionality ổn định. Phase A-C cung cấp giá trị ngay lập tức mà không phụ thuộc embedding service.

**Thay thế được xem xét:** Tích hợp sqlite-vec ngay. Loại bỏ vì scope quá rộng cho một release.

---

### Decision 6: Semantic search thực hiện ở tầng Python (dms-mcp hoặc chatbot), không ở dms-engine C#

**Quyết định:** Embedding generation và cosine similarity tính toán trong Python service (chatbot hoặc OCR service). dms-engine chỉ lưu và trả về embedding BLOB; tính toán similarity là trách nhiệm caller.

**Lý do:** Thư viện ML (sentence-transformers, numpy) có ecosystem Python tốt hơn .NET. dms-engine giữ responsibility là storage + SQL filtering, không phải ML inference.

---

### Decision 7: `retention_period` dùng enum string, không phải integer

**Quyết định:** Lưu `retention_period` là TEXT với các giá trị `"10y"`, `"20y"`, `"50y"`, `"permanent"`.

**Lý do:** Dễ đọc trong SQL query và log. Filter API rõ ràng hơn khi dùng `retention_period=permanent` thay vì `retention_period=4`. Tương lai có thể thêm giá trị mới (e.g., `"5y"`) mà không cần migration enum.

---

### Decision 8: Create document không cần file — chỉ `doc_number` bắt buộc

**Quyết định:** Thêm endpoint `POST /api/documents/register` chấp nhận metadata JSON không có file. Chỉ `doc_number` (Số ký hiệu) là trường bắt buộc; các trường TT02/2019 khác là optional.

**Lý do:** Trong quy trình hành chính, văn bản thường được biết trước (có số ký hiệu, loại, cơ quan) trước khi bản scan/PDF sẵn sàng. Cho phép tạo bản ghi trước, đính kèm file sau giúp workflow linh hoạt hơn. Status khởi tạo là `pending`.

**Thay thế được xem xét:** Bắt buộc file khi tạo (giữ như hiện tại). Loại bỏ vì không phù hợp workflow nhập liệu hành chính.

---

### Decision 9: File upload trong View page — tự trigger OCR

**Quyết định:** Trang View hiển thị form upload khi `file_path = null`. Endpoint `POST /api/documents/{id}/file` nhận multipart file → lưu file → tự động set `trigger_ocr = true` (tương đương PATCH với `trigger_ocr`).

**Lý do:** Tách biệt 2 action (upload file và trigger OCR) tạo ra nguy cơ quên bước OCR. Auto-trigger sau upload là default behavior hợp lý — người dùng vẫn có thể Re-run OCR thủ công sau đó.

**Thay thế được xem xét:** Hiển thị nút OCR riêng sau upload. Loại bỏ vì thêm friction không cần thiết.

## Risks / Trade-offs

**[Risk] FTS5 rebuild index khi alter virtual table** → Sau migration thêm cột `subject`, `issuing_org` vào FTS5, phải rebuild index thủ công cho dữ liệu hiện có:
```sql
INSERT INTO documents_fts(documents_fts) VALUES('rebuild');
```
Đây là operation blocking (tạm thời lock read). **Mitigation:** Chạy rebuild trong maintenance window hoặc dùng `content=''` lazy rebuild.

**[Risk] LIKE query chậm trên cột code fields không có index** → Nếu thiếu index trên `dossier_code`, `document_code`, `doc_number`, LIKE scan toàn bảng. **Mitigation:** Tạo SQL index trên 3 cột này trong migration.

**[Risk] `is_active=0` document type vẫn được tham chiếu** → Nếu soft delete một loại đang được dùng, tài liệu vẫn hiển thị `doc_type` trỏ tới inactive type. **Mitigation:** Kiểm tra count tài liệu dùng type (`SELECT COUNT(*) FROM documents WHERE doc_type = @code`) trước khi soft delete; trả lỗi 409 nếu còn tài liệu active.

**[Risk] Semantic search Phase D tăng latency đáng kể** → Embedding sinh cho mỗi query là ~100ms với small model trên CPU. **Mitigation:** Cache embedding của query phổ biến; chỉ enable semantic mode khi user chọn explicit.

## Migration Plan

### Bước 1: Tạo migration EF Core (additive)
- Thêm bảng `document_types` với seed data 10 loại phổ biến.
- Thêm 8 cột nullable vào bảng `documents`.
- Thêm SQL indexes mới.
- Chạy: `dotnet ef migrations add AddTT02MetadataAndDocumentTypes`

### Bước 2: Rebuild FTS5 index
- Drop và recreate `documents_fts` virtual table với columns mới.
- Chạy `INSERT INTO documents_fts(documents_fts) VALUES('rebuild')`.

### Bước 3: Deploy dms-engine
- `dotnet ef database update` — migration tự chạy khi startup (đã cấu hình trong `Program.cs`).
- Verify: `GET /api/document-types` trả về 10 loại seed.

### Bước 4: Deploy dms-mcp
- Cập nhật tools, deploy Python service.
- Test: gọi `list_document_types` tool trả về đúng danh mục.

### Rollback
- Migration là additive → không cần rollback schema phức tạp.
- Nếu cần rollback: `dotnet ef database update <prev-migration>` — sẽ drop bảng `document_types` và 8 cột mới (dữ liệu cột mới bị mất nhưng dữ liệu cũ an toàn).

## Open Questions

1. **Mã hồ sơ và mã tài liệu có cần auto-generate hay nhập thủ công?** — Hiện thiết kế là nhập thủ công. Nếu cần auto-generate theo quy ước TT02/2019, cần thêm sequence/counter logic.

2. **Issuing org có cần bảng danh mục riêng?** — Hiện design là TEXT tự do (LIKE search). Nếu cần chuẩn hóa cơ quan ban hành (e.g., tránh "Bộ Nội vụ" vs "BỘ NỘI VỤ"), cần thêm bảng `issuing_orgs`. Đề xuất: để Phase sau khi có đủ dữ liệu thực tế.

3. **Search mode semantic: activate khi nào?** — Phase D. Cần quyết định: luôn chạy hybrid (keyword + semantic re-rank) hay chỉ khi user chọn explicit? Hybrid tốt hơn UX nhưng tốn compute.

4. **FTS5 tokenizer không dấu fallback?** — Khi user gõ không dấu (thiếu dấu), FTS5 với `remove_diacritics 0` sẽ không match văn bản có dấu. Cần xử lý ở application layer (auto-add dấu?) hay chấp nhận miss? Đề xuất: ghi nhận là known limitation, không fix trong release này.
