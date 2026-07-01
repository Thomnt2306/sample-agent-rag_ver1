## 1. dms-engine — Document Type Catalog

- [x] 1.1 Tạo entity `DocumentType` (`Data/DocumentType.cs`) với các fields: Id, Code, Name, Description, IsActive, CreatedAt, UpdatedAt
- [x] 1.2 Thêm `DbSet<DocumentType>` vào `DmsDbContext`; cấu hình unique index trên `code`
- [x] 1.3 Tạo `DocumentTypeRepository` với các methods: `GetAll()`, `GetActive()`, `GetById()`, `Insert()`, `Update()`, `SoftDelete()`, `IsInUse()`
- [x] 1.4 Tạo EF Core migration `AddDocumentTypesTable` — thêm bảng `document_types` với seed data 10 loại phổ biến
- [x] 1.5 Tạo `DocumentTypesController` với endpoints: `GET /api/document-types`, `GET /api/document-types/active`, `POST`, `PUT /{id}`, `DELETE /{id}` (admin phân quyền)
- [x] 1.6 Implement kiểm tra `IsInUse` trong DELETE — trả 409 nếu còn tài liệu tham chiếu
- [x] 1.7 Tạo Razor Pages `/DocumentTypes` (list, create form, edit form) cho `SystemAdmin`
- [x] 1.8 Thêm link "Loại tài liệu" vào navigation menu trong `_Layout.cshtml` (chỉ hiển thị với `SystemAdmin`)

## 2. dms-engine — TT02/2019 Metadata Migration

- [x] 2.1 Cập nhật entity `Document.cs` — thêm 7 properties mới: `DossierCode`, `DocumentCode`, `DocNumber`, `IssuedDate`, `IssuingOrg`, `Subject`, `RetentionPeriod`. Không thêm `DocTypeId`; cột `DocType` (đã có) giữ nguyên lưu `code` FK. Thêm `[NotMapped] DocTypeInfo` navigation.
- [x] 2.2 Cập nhật `DmsDbContext.OnModelCreating` — cấu hình unique index trên `document_code`, SQL indexes trên `doc_type`, `issuing_org`, `issued_date`, `retention_period` (không cần FK navigation property).
- [x] 2.3 Tạo EF Core migration `AddTT02MetadataFields` — thêm 7 cột nullable + `UNIQUE` trên `document_code` + SQL indexes; không thêm cột `doc_type_id`.
- [x] 2.4 Rebuild FTS5 virtual table trong migration: drop cũ, recreate với `subject`, `issuing_org`, `extracted_text`, `summarized_text` và tokenizer `unicode61 remove_diacritics 0`, cập nhật 3 triggers (insert/update/delete) include `summarized_text`.
- [x] 2.5 Cập nhật `DocumentRecord` DTO — thêm 7 fields mới + `DocTypeName` string (từ JOIN `document_types`); không có nested `DocTypeInfo` object phức tạp.
- [x] 2.6 Cập nhật `DocumentRepository.UpdateDocument` — xử lý 7 fields mới; validate `doc_type` code tồn tại trong `document_types` (active check).

## 3. dms-engine — PATCH API Validation

- [x] 3.1 Cập nhật `DocumentsController.Patch` — parse và validate `doc_type` (kiểm tra code tồn tại trong `document_types` và `is_active=true`), `retention_period` (enum), `issued_date` (YYYY-MM-DD format), và 5 text fields còn lại.
- [x] 3.2 Trả lỗi 400 phù hợp: `invalid_retention_period`, `invalid_doc_type_code` (code không tồn tại hoặc inactive), `invalid_date_format`, `document_code_exists`.
- [x] 3.3 Cập nhật `DocumentsController.GetById` và `List` — JOIN với `document_types` để trả `doc_type_name` trong response.

## 4. dms-engine — Enhanced Search API

- [x] 4.1 Cập nhật `DocumentRepository.SearchDocuments` — thêm parameters: `docType` (code string), `issuingOrg`, `retentionPeriod`, `issuedFrom`, `issuedTo`, `status`.
- [x] 4.2 Cập nhật SQL query trong `SearchDocuments` — UNION FTS5 match (subject + issuing_org + extracted_text + summarized_text) với LIKE match (dossier_code + document_code + doc_number); apply tất cả filters; LEFT JOIN `document_types` ON `doc_type = code`.
- [x] 4.3 Cập nhật `DocumentsController.Search` — thêm `[FromQuery]` parameters mới (`doc_type` thay vì `doc_type_id`); validate và truyền vào repository.
- [x] 4.4 Thêm `search_mode` parameter (keyword/semantic) — implement fallback to keyword khi semantic chưa có, trả `search_mode_used` và `warning` trong response.
- [ ] 4.5 Viết unit tests cho `DocumentRepository.SearchDocuments` — test filter combinations, date range, LIKE match.

## 5. dms-engine — Search & View GUI

- [x] 5.1 Redesign `Pages/Search.cshtml` — thêm filter panel với: dropdown Loại văn bản (fetch từ API via JS), dropdown Thời hạn (static), input Cơ quan ban hành, date range Từ/Đến
- [x] 5.2 Cập nhật `Pages/Search.cshtml.cs` — thêm model binding cho các filter params mới; truyền vào repository call
- [x] 5.3 Cập nhật search results table — thêm cột `document_code`, `issuing_org`, `issued_date`; hiển thị `doc_type.name` thay vì raw string
- [x] 5.4 Thêm button "Xóa bộ lọc" link trên trang Search
- [x] 5.5 Bổ sung section “Thông tin lưu trữ” vào `Pages/View.cshtml` — hiển thị 7 metadata fields với labels tiếng Việt
- [x] 5.6 Thêm inline edit form trong “Thông tin lưu trữ” (JS toggle edit/save/cancel); dropdown Loại tài liệu load từ `/api/document-types/active` (public, không cần auth); PATCH on save
- [x] 5.7 Phân quyền: chỉ `DocumentManager` và `SystemAdmin` thấy nút Edit trong section biên mục

## 5b. dms-engine — Create Document và File Upload

- [x] 5b.1 Thêm endpoint `POST /api/documents/register` — nhận JSON body với chỉ `doc_number` bắt buộc; các trường TT02/2019 khác optional; tạo record với `status = "pending"`, `file_path = null`; trả 201 Created.
- [x] 5b.2 Thêm endpoint `POST /api/documents/{id}/file` — nhận multipart form file; lưu file vào `data/dms/uploads/`; cập nhật `file_path`, `status = "processing"`; tự động trigger OCR (gọi OCR service).
- [x] 5b.3 Cập nhật `Pages/View.cshtml` — nếu `file_path == null`, hiển thị form upload file (HTML multipart); ẩn form nếu đã có file.
- [x] 5b.4 Thêm nút “Chạy lại OCR ↺” trên trang View — hiển thị khi `status in ("failed", "completed")` và user là DocumentManager/SystemAdmin; gọi `PATCH /api/documents/{id}` với `{ "trigger_ocr": true }` (endpoint đã tồn tại).
- [x] 5b.5 Thêm Razor Page `Pages/Documents/Register.cshtml` cho phép DocumentManager tạo tài liệu mới chỉ với số ký hiệu.

## 6. dms-mcp — Client & Tool Updates

- [x] 6.1 Thêm hàm `search_documents()` vào `client.py` — gọi `GET /api/documents/search` với tất cả filter params
- [x] 6.2 Thêm hàm `list_document_types()` vào `client.py` — gọi `GET /api/document-types/active`
- [x] 6.3 Thêm tool `search_documents` vào `tools/documents.py` — với đầy đủ docstring mô tả tất cả filter params cho LLM agent
- [x] 6.4 Thêm tool `list_document_types` vào `tools/documents.py` — `readOnlyHint=True`, cache đơn giản (module-level dict với TTL 60s)
- [x] 6.5 Cập nhật `update_document_metadata` — thêm 7 params mới; tham số `doc_type` nhận code (không phải UUID); docstring cập nhật hướng dẫn dùng `list_document_types()` để resolve code.
- [x] 6.6 Cập nhật `list_pending_documents` — thêm params `doc_type` (code), `issuing_org`, `retention_period`, `issued_from`, `issued_to`; backward compat với `doc_type` string cũ.
- [x] 6.7 Register tools mới trong `tools/__init__.py` và `main.py`

## 7. Semantic Search — Phase D (sau khi Phase A-C hoàn thành)

- [ ] 7.1 Tạo migration `AddDocumentEmbeddings` — bảng `document_embeddings` (document_id PK FK, embedding BLOB, model_name, indexed_at)
- [ ] 7.2 Tạo Python embedding service module (`src/ocr-service/` hoặc standalone) — load `multilingual-e5-small`, encode text, trả float32 array
- [ ] 7.3 Implement embedding trigger: khi `subject` hoặc `issuing_org` được update → async call embedding service → lưu vào `document_embeddings`
- [ ] 7.4 Thêm endpoint `POST /api/documents/embed-all` (admin only) — batch generate embeddings cho tất cả tài liệu chưa có embedding
- [ ] 7.5 Implement semantic search trong `DocumentRepository` — nhận query vector, tính cosine similarity với BLOBs, return top-K IDs + scores
- [ ] 7.6 Tích hợp semantic mode vào `SearchDocuments` — khi `search_mode=semantic` và embeddings có sẵn, dùng vector search trước rồi apply SQL filters
- [ ] 7.7 Cập nhật `search_documents` MCP tool — truyền `search_mode=semantic` khi agent yêu cầu
- [ ] 7.8 Viết unit tests: embedding generation, cosine similarity, semantic fallback behavior

## 8. Testing & Verification

- [ ] 8.1 Test end-to-end: upload tài liệu → biên mục metadata → tìm kiếm theo từng filter → verify kết quả
- [ ] 8.2 Test phân quyền: Viewer chỉ đọc, DocumentManager sửa metadata, SystemAdmin quản lý danh mục
- [ ] 8.3 Test MCP tools: gọi `search_documents`, `list_document_types`, `update_document_metadata` qua MCP HTTP client
- [ ] 8.4 Test chatbot agent: nhập câu tự nhiên "tìm nghị quyết 2025" → agent gọi `list_document_types` → `search_documents` → trả kết quả
- [ ] 8.5 Cập nhật `README.md` của dms-engine với mô tả API mới và hướng dẫn biên mục tài liệu
