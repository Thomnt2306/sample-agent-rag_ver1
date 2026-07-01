## Why

Hệ thống DMS hiện tại lưu trữ tài liệu với metadata tối thiểu (`doc_type` chuỗi tự do, không có chuẩn). Để đáp ứng yêu cầu lưu trữ hành chính theo **Thông tư 02/2019/TT-BNV** và nâng cao khả năng tìm kiếm, cần bổ sung metadata chuẩn (mã hồ sơ, số ký hiệu, cơ quan ban hành, trích yếu, thời hạn lưu trữ), quản lý danh mục loại tài liệu có kiểm soát, và nâng cấp engine tìm kiếm hỗ trợ lọc đa chiều và tìm kiếm ngữ nghĩa — để cả giao diện web lẫn chatbot agent có thể khai thác hiệu quả.

## What Changes

- **dms-engine schema**: Thêm bảng `document_types` (danh mục loại tài liệu) và 7 cột metadata mới vào bảng `documents` theo TT 02/2019/TT-BNV: `dossier_code`, `document_code`, `doc_number`, `issued_date`, `issuing_org`, `subject`, `retention_period`. Cột `doc_type` (đã có) được nâng cấp để lưu `code` từ bảng `document_types` (FK theo code, không thêm cột `doc_type_id` UUID mới).
- **Document type catalog API**: CRUD REST API `/api/document-types` cho phép `SystemAdmin` quản lý danh mục; endpoint `/api/document-types/active` public (AllowAnonymous) để dùng cho cả frontend và MCP tools.
- **Enhanced search API**: Nâng cấp `GET /api/documents/search` hỗ trợ filter theo `doc_type` (code), `issuing_org`, `retention_period`, `issued_from`/`issued_to`; keyword search mở rộng sang `subject`, `dossier_code`, `document_code`, `doc_number`.
- **FTS5 mở rộng**: Cập nhật virtual table `documents_fts` index thêm `subject`, `issuing_org`, và `summarized_text`; cập nhật triggers.
- **Metadata edit GUI**: Bổ sung form biên mục trên trang `/view/{id}` với đầy đủ trường TT02/2019 và dropdown loại tài liệu.
- **Search GUI redesign**: Trang `/search` có thêm bộ lọc loại văn bản, thời hạn, cơ quan ban hành, date range.
- **Document type admin pages**: Razor Pages `/DocumentTypes` cho `SystemAdmin` CRUD danh mục.
- **Create document with metadata**: Endpoint `POST /api/documents/register` cho phép tạo tài liệu không cần file; chỉ bắt buộc `doc_number` (Số ký hiệu); các trường còn lại optional. Upload file và trigger OCR sau khi tạo.
- **File upload trong View page**: Nếu tài liệu chưa có file, hiển thị form upload trên trang View; sau upload tự động trigger OCR. Nút “Re-run OCR” cho tài liệu đã có file nhưng OCR failed hoặc cần chạy lại.
- **dms-mcp tools**: Thêm `search_documents`, `list_document_types`; cập nhật `list_pending_documents` và `update_document_metadata` với fields mới (`doc_type` dùng code không phải UUID).
- **Semantic search (Phase D)**: Embedding indexing cho `subject` + `issuing_org`; vector similarity search qua mode `search_mode=semantic`.

## Capabilities

### New Capabilities

- `doc-type-catalog`: Quản lý danh mục loại tài liệu — bảng `document_types`, CRUD API (`/api/document-types`), Razor Pages admin, endpoint `/api/document-types/active` public (AllowAnonymous) cho dropdown và MCP tools. Admin có thể thêm/sửa/vô hiệu hóa loại; seed data với 10 loại phổ biến.
- `document-metadata-compliance`: Biên mục tài liệu theo TT 02/2019/TT-BNV — 7 trường metadata mới trên entity `Document`, migration additive, PATCH endpoint cập nhật, form biên mục trên trang View, validation enum `retention_period` và code `doc_type` (cậu trúc FK theo code thay vì UUID).
- `document-search-advanced`: Tìm kiếm và lọc tài liệu nâng cao — endpoint `GET /api/documents/search` nhận thêm filter (`doc_type` code, `issuing_org`, `retention_period`, `issued_from`, `issued_to`); keyword search trên `subject + dossier_code + document_code + doc_number + extracted_text`; FTS5 mở rộng với tokenizer `unicode61 remove_diacritics 0` và index `summarized_text`.
- `document-create-with-metadata`: Tạo tài liệu không cần file — endpoint `POST /api/documents/register` chỉ yêu cầu `doc_number` (Số ký hiệu); các trường TT02/2019 khác optional; status khởi tạo là `pending`. File upload và OCR có thể thực hiện sau.
- `document-search-gui`: Giao diện tìm kiếm nâng cao — trang `/search` với dropdown loại văn bản (dynamic, fetch từ API), dropdown thời hạn (static), input cơ quan, date range từ/đến; bảng kết quả hiển thị thêm `document_code`, `subject`, `issuing_org`, `issued_date`.
- `mcp-document-search-tools`: Công cụ tìm kiếm cho agent — tool `search_documents` với đầy đủ filter (dùng `doc_type` code); tool `list_document_types` cho agent biết danh mục trước khi filter; cập nhật `update_document_metadata` nhận các trường TT02/2019.
- `document-file-upload-on-edit`: Upload file trong View page — nếu tài liệu chưa có file, hiển thị form upload; sau upload tự trigger OCR. Nút “Chạy lại OCR” hiển khi status=failed hoặc completed (cho phép re-run).
- `document-semantic-search`: Tìm kiếm ngữ nghĩa — embedding sinh cho `subject` + `issuing_org`, lưu bảng `document_embeddings`; endpoint search mode `semantic`; model `multilingual-e5-small` hoặc tương đương.

### Modified Capabilities

- `dms-document-crud`: Endpoint PATCH `/api/documents/{id}` mở rộng nhận thêm 8 trường metadata mới; `DocumentRecord` DTO cập nhật; `DocumentRepository.UpdateDocument` xử lý các trường mới.
- `dms-search`: FTS5 virtual table `documents_fts` rebuild index thêm `subject`, `issuing_org`; SQL query tìm kiếm thay đổi để union FTS5 match với LIKE trên code fields; response thêm trường `doc_type` (object) thay vì chuỗi.

## Impact

- **dms-engine**: EF Core migration mới (additive, không drop cột); `Document.cs` thêm 7 properties (không có `DocTypeId`; `doc_type` lưu code); `DocumentType.cs` entity mới; `DmsDbContext` thêm `DbSet<DocumentType>`; `DocumentRepository` mở rộng; 2 controller mới/cập nhật; 4+ Razor Pages; 2 endpoints mới (`/register`, `/{id}/file`); SQL indexes mới.
- **dms-mcp**: `client.py` thêm 2 hàm mới (`search_documents`, `list_document_types`); `tools/documents.py` thêm 2 tools + cập nhật 2 tools hiện có; filter params dùng `doc_type` code (backward compat với dms-mcp hiện tại).
- **Không breaking**: `doc_type` TEXT column giữ nguyên, nay là FK theo code — dms-mcp hiện tại đã dùng `doc_type="nghi_quyet"` nên backward compat 100%; các API hiện có không thay đổi contract.
- **Dependencies**: Thêm NuGet/Python packages cho semantic search (Phase D): `sentence-transformers` hoặc equivalent.
- **DB migration**: Migration additive — dữ liệu hiện có an toàn; cột mới nullable; FTS5 index cần rebuild sau migration (thêm `summarized_text`).
