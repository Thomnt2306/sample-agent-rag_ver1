## ADDED Requirements

### Requirement: Document type catalog table
The system SHALL maintain a `document_types` table with fields: `id` (UUID PK), `code` (TEXT UNIQUE), `name` (TEXT), `description` (TEXT nullable), `is_active` (INTEGER default 1), `created_at`, `updated_at`.

#### Scenario: Seed data present on first startup
- **WHEN** the application starts and `document_types` table is empty
- **THEN** the system SHALL insert 10 default document types including: nghi_quyet (Nghị quyết), quyet_dinh (Quyết định), thong_bao (Thông báo), chi_thi (Chỉ thị), cong_van (Công văn), bao_cao (Báo cáo), to_trinh (Tờ trình), bien_ban (Biên bản), hop_dong (Hợp đồng), khac (Khác)

### Requirement: List active document types
The system SHALL provide `GET /api/document-types/active` returning only types with `is_active = 1`, ordered by name. This endpoint is **public (AllowAnonymous)** — accessible without authentication for use by MCP tools and frontend dropdowns.

#### Scenario: Returns only active types
- **WHEN** a GET request is made to `/api/document-types/active`
- **THEN** the response SHALL return a JSON array of active document types with fields `code`, `name`

#### Scenario: Anonymous access allowed
- **WHEN** an unauthenticated client (including MCP server running as service account) requests `/api/document-types/active`
- **THEN** the system SHALL return 200 OK (no auth required)

### Requirement: List all document types (admin)
The system SHALL provide `GET /api/document-types` returning all types including inactive, accessible only to `SystemAdmin`.

#### Scenario: Admin sees all types including inactive
- **WHEN** a `SystemAdmin` user requests `GET /api/document-types`
- **THEN** the response SHALL return all document types with `is_active` field included

#### Scenario: Non-admin access denied
- **WHEN** a user without `SystemAdmin` role requests `GET /api/document-types`
- **THEN** the system SHALL return 403 Forbidden

### Requirement: Create document type
The system SHALL provide `POST /api/document-types` (SystemAdmin only) to create a new type. `code` MUST be unique and non-empty; `name` MUST be non-empty.

#### Scenario: Successful creation
- **WHEN** a `SystemAdmin` POSTs `{ "code": "quy_trinh", "name": "Quy trình" }` to `/api/document-types`
- **THEN** the system SHALL return 201 Created with the new document type record

#### Scenario: Duplicate code rejected
- **WHEN** a `SystemAdmin` attempts to create a type with a `code` that already exists
- **THEN** the system SHALL return 409 Conflict with `{ "error": "code_exists" }`

### Requirement: Update document type
The system SHALL provide `PUT /api/document-types/{id}` (SystemAdmin only) to update `name` and `description`.

#### Scenario: Successful update
- **WHEN** a `SystemAdmin` PUTs `{ "name": "Nghị quyết HĐND" }` to `/api/document-types/{id}`
- **THEN** the system SHALL return 200 OK with the updated record

### Requirement: Soft delete document type
The system SHALL provide `DELETE /api/document-types/{id}` (SystemAdmin only) that sets `is_active = 0`. MUST reject if documents still reference the type.

#### Scenario: Soft delete succeeds when no documents reference
- **WHEN** a `SystemAdmin` deletes a document type with no active document references
- **THEN** the system SHALL set `is_active = 0` and return 200 OK

#### Scenario: Delete rejected when documents exist
- **WHEN** a `SystemAdmin` attempts to delete a document type that has documents referencing it via `doc_type = code`
- **THEN** the system SHALL return 409 Conflict with `{ "error": "type_in_use", "count": <n> }`

### Requirement: Admin Razor Pages for document types
The system SHALL provide Razor Pages at `/DocumentTypes` for `SystemAdmin` to manage the catalog via browser.

#### Scenario: Admin can view list page
- **WHEN** a `SystemAdmin` navigates to `/DocumentTypes`
- **THEN** the page SHALL display all document types with name, code, status, and action buttons (Edit, Deactivate)

#### Scenario: Admin can create new type via form
- **WHEN** a `SystemAdmin` submits the create form with valid code and name
- **THEN** the system SHALL save the new type and redirect to the list page
