## ADDED Requirements

### Requirement: Filter panel on search page
The search page at `/search` SHALL include a filter panel with: (1) dropdown "Loại văn bản" populated from `/api/document-types/active`, (2) dropdown "Thời hạn lưu trữ" with static options (Tất cả / 10 năm / 20 năm / 50 năm / Vĩnh viễn), (3) text input "Cơ quan ban hành", (4) date range inputs "Ngày ban hành từ / đến".

#### Scenario: Loại văn bản dropdown loads from API
- **WHEN** user opens the search page
- **THEN** the "Loại văn bản" dropdown SHALL be populated with active document types from `/api/document-types/active`; each option value is the type's `code` (e.g., `nghi_quyet`), not UUID

#### Scenario: Date range filter applied
- **WHEN** user enters "Từ ngày" and "Đến ngày" and submits the search form
- **THEN** the page SHALL append `issued_from` and `issued_to` query params to the search request

#### Scenario: All filters combined
- **WHEN** user fills keyword + selects doc type + retention period + date range
- **THEN** all filter values SHALL be passed as query params including `doc_type=<code>` (not `doc_type_id`) in the GET request to `/api/documents/search`

#### Scenario: Reset filters
- **WHEN** user clicks a "Xóa bộ lọc" link
- **THEN** all filter fields SHALL be cleared and page reloaded with only the keyword

### Requirement: Search results table shows metadata fields
The search results table SHALL display columns: Mã tài liệu (`document_code`), Trích yếu (`subject`), Loại (`doc_type.name`), Cơ quan ban hành (`issuing_org`), Ngày ban hành (`issued_date`), Thao tác (link Xem).

#### Scenario: document_code shown in results
- **WHEN** a search returns documents with `document_code` set
- **THEN** the table SHALL display the `document_code` value in the first column

#### Scenario: Snippet shown when subject empty
- **WHEN** a result has no `subject` but has a text `snippet` from FTS5
- **THEN** the snippet SHALL be displayed in the Trích yếu column with bold-highlighted keywords

### Requirement: Search page is accessible without re-authentication
The search page SHALL be accessible to all authenticated users (Viewer, DocumentManager, SystemAdmin).

#### Scenario: Viewer can search
- **WHEN** a `Viewer` role user navigates to `/search`
- **THEN** the page SHALL load and display the search form with results

### Requirement: Metadata section on View page
The document view page at `/view/{id}` SHALL display a "Thông tin lưu trữ" section showing all 7 TT02/2019 fields plus `doc_type` with labels in Vietnamese.

#### Scenario: Read-only display for Viewer
- **WHEN** a `Viewer` opens `/view/{id}` where the document has TT02/2019 metadata
- **THEN** the section SHALL display all available fields as read-only text

#### Scenario: Empty fields shown as placeholder
- **WHEN** a field like `dossier_code` is null/empty
- **THEN** the UI SHALL show "—" (em dash) as placeholder

### Requirement: File upload form on View page when no file attached
The document view page SHALL show a file upload form when `file_path` is null (document created via `/register` or file missing).

#### Scenario: Upload form visible when no file
- **WHEN** a `DocumentManager` opens `/view/{id}` and document has no file
- **THEN** the page SHALL display a file upload form accepting .pdf, .jpg, .png files with an "Upload và OCR" button

#### Scenario: Upload auto-triggers OCR
- **WHEN** a file is uploaded successfully via the View page form
- **THEN** the system SHALL call `POST /api/documents/{id}/file`, auto-trigger OCR, update status to "processing", and refresh the page

#### Scenario: Re-upload replaces existing file
- **WHEN** a document already has a file and user uploads a new file
- **THEN** the existing file SHALL be replaced and OCR re-triggered

### Requirement: Re-run OCR button on View page
The document view page SHALL show a "Chạy lại OCR ↺" button for `DocumentManager` and `SystemAdmin` when the document has a file and `status in ("failed", "completed")`.

#### Scenario: Re-run OCR button triggers re-processing
- **WHEN** a `DocumentManager` clicks "Chạy lại OCR" on a document with `status=failed`
- **THEN** the page SHALL send `PATCH /api/documents/{id}` with `{ "trigger_ocr": true }`, display a loading indicator, and poll for status change

#### Scenario: Button not shown for Viewer role
- **WHEN** a `Viewer` opens `/view/{id}`
- **THEN** no "Chạy lại OCR" button SHALL be displayed

### Requirement: Document type admin pages at /DocumentTypes
The system SHALL provide Razor Pages for `SystemAdmin` at `/DocumentTypes` (list), `/DocumentTypes/Create` (create form), `/DocumentTypes/Edit/{id}` (edit form).

#### Scenario: List page shows all types with status
- **WHEN** admin navigates to `/DocumentTypes`
- **THEN** all document types SHALL be shown with active/inactive badge and Edit/Deactivate buttons

#### Scenario: Navigation link in admin menu
- **WHEN** a `SystemAdmin` is logged in
- **THEN** the navigation menu SHALL include a link to `/DocumentTypes`
