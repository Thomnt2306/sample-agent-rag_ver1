## MODIFIED Requirements

### Requirement: Patch document fields
The PATCH `/api/documents/{id}` endpoint SHALL accept and persist 7 additional metadata fields: `dossier_code`, `document_code`, `doc_number`, `issued_date`, `issuing_org`, `subject`, `retention_period`, plus `doc_type` (code string). Validation rules apply per `document-metadata-compliance` spec. The `doc_type` field stores the `code` value directly (e.g., `"nghi_quyet"`) — no separate `doc_type_id` UUID field.

#### Scenario: Update new metadata fields
- **WHEN** a PATCH request body contains `{ "subject": "Quy định về...", "issued_date": "2025-03-15", "doc_type": "nghi_quyet" }`
- **THEN** all three fields SHALL be persisted directly

#### Scenario: Existing fields still work
- **WHEN** a PATCH request contains only legacy fields (`status`, `entities`, `metadata`, `extracted_text`)
- **THEN** the existing behavior is unchanged

#### Scenario: Invalid issued_date rejected
- **WHEN** a PATCH request sets `issued_date` to `"2025/03/15"` (wrong format)
- **THEN** the system SHALL return 400 Bad Request with `{ "error": "invalid_date_format", "expected": "YYYY-MM-DD" }`

### Requirement: DocumentRecord DTO includes new fields
The `DocumentRecord` record type SHALL include all 7 new metadata fields plus `doc_type` (code) and `doc_type_name` (derived from JOIN). All API responses that return a document record SHALL include these fields.

#### Scenario: GET /api/documents/{id} returns new fields
- **WHEN** a document with metadata fields is retrieved via `GET /api/documents/{id}`
- **THEN** the response JSON SHALL include `dossier_code`, `document_code`, `doc_number`, `issued_date`, `issuing_org`, `subject`, `retention_period`, `doc_type` (code), and `doc_type_name` (display name)

### Requirement: Create document with metadata (no file required)
The system SHALL expose `POST /api/documents/register` accepting JSON with only `doc_number` required. All other TT02/2019 fields are optional. When no file is provided, document is created with `status = "pending"` and `file_path = null`.

#### Scenario: Create document record without file
- **WHEN** a POST request to `/api/documents/register` provides `{ "doc_number": "05/2025/NQ-HĐND", "doc_type": "nghi_quyet" }`
- **THEN** the system SHALL return 201 Created with the new document record (status=pending, file_path=null)

#### Scenario: Missing doc_number rejected
- **WHEN** a POST request to `/api/documents/register` omits `doc_number`
- **THEN** the system SHALL return 400 Bad Request with `{ "error": "doc_number_required" }`

### Requirement: File upload for existing document
The system SHALL expose `POST /api/documents/{id}/file` for uploading a file to an existing document. On successful upload, OCR is automatically triggered.

#### Scenario: Upload file triggers OCR
- **WHEN** a DocumentManager POSTs a file to `/api/documents/{id}/file`
- **THEN** the system SHALL save the file, update `file_path`, set `status = "processing"`, and trigger OCR

#### Scenario: Re-upload replaces existing file
- **WHEN** a file is uploaded to a document that already has a file
- **THEN** the old file SHALL be replaced and OCR re-triggered
