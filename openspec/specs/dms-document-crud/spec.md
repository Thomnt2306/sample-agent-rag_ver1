# dms-document-crud Specification

## Purpose
TBD - created by archiving change build-dms-engine. Update Purpose after archive.
## Requirements
### Requirement: Upload document
The system SHALL accept a document file upload (PDF, JPEG, PNG) via `POST /api/documents` with `multipart/form-data` containing the file and optional `doc_type` field. On success it SHALL return a JSON document record with `status: "pending"` and a generated UUID `id`.

#### Scenario: Successful PDF upload
- **WHEN** a client sends `POST /api/documents` with a valid PDF file
- **THEN** the system returns HTTP 201 with a JSON body containing `id`, `filename`, `status: "pending"`, `created_at`

#### Scenario: Successful image upload
- **WHEN** a client sends `POST /api/documents` with a JPEG or PNG file
- **THEN** the system returns HTTP 201 with `status: "pending"` and the correct `mime_type`

#### Scenario: Unsupported file type rejected
- **WHEN** a client uploads a file with MIME type other than `application/pdf`, `image/jpeg`, or `image/png`
- **THEN** the system returns HTTP 400 with `{"error": "unsupported_file_type"}`

#### Scenario: Missing file rejected
- **WHEN** a client sends `POST /api/documents` with no file part
- **THEN** the system returns HTTP 400 with `{"error": "file_required"}`

---

### Requirement: Get document by ID
The system SHALL return full document details via `GET /api/documents/:id`.

#### Scenario: Document found
- **WHEN** a client requests `GET /api/documents/:id` with a valid existing ID
- **THEN** the system returns HTTP 200 with all document fields including `extracted_text`, `confidence`, `entities`, and `metadata`

#### Scenario: Document not found
- **WHEN** a client requests `GET /api/documents/:id` with an ID that does not exist
- **THEN** the system returns HTTP 404 with `{"error": "not_found"}`

---

### Requirement: List documents
The system SHALL return a paginated list of documents via `GET /api/documents` supporting query params `status`, `doc_type`, `limit` (default 20), and `offset` (default 0).

#### Scenario: List all documents
- **WHEN** a client sends `GET /api/documents` with no filters
- **THEN** the system returns HTTP 200 with an array of document summaries and a `total` count

#### Scenario: Filter by status
- **WHEN** a client sends `GET /api/documents?status=needs_review`
- **THEN** the system returns only documents with `status: "needs_review"`

---

### Requirement: Update document
The system SHALL allow partial updates to a document record via `PATCH /api/documents/:id`. Updatable fields: `doc_type`, `status`, `entities`, `metadata`, `extracted_text`. A special field `trigger_ocr: true` SHALL re-trigger OCR processing for the document.

#### Scenario: Update doc_type
- **WHEN** a client sends `PATCH /api/documents/:id` with `{"doc_type": "invoice"}`
- **THEN** the system returns HTTP 200 with the updated document record and updated `updated_at`

#### Scenario: Re-trigger OCR
- **WHEN** a client sends `PATCH /api/documents/:id` with `{"trigger_ocr": true}`
- **THEN** the system sets `status: "processing"`, initiates OCR call in background, returns HTTP 200

#### Scenario: Update non-existent document
- **WHEN** a client sends `PATCH /api/documents/:id` with a non-existent ID
- **THEN** the system returns HTTP 404

#### Scenario: Update extracted_text
- **WHEN** a client sends `PATCH /api/documents/:id` with `{"extracted_text": "<corrected content>"}`
- **THEN** the system updates `extracted_text` in the document record and returns HTTP 200 with the updated document

#### Scenario: Update extracted_text with null clears the field
- **WHEN** a client sends `PATCH /api/documents/:id` with `{"extracted_text": null}`
- **THEN** the system sets `extracted_text` to null and returns HTTP 200

---

### Requirement: Delete document
The system SHALL delete a document record and its stored file via `DELETE /api/documents/:id`.

#### Scenario: Successful delete
- **WHEN** a client sends `DELETE /api/documents/:id` for an existing document
- **THEN** the system deletes the DB record, removes the file from disk, and returns HTTP 204

#### Scenario: Delete non-existent document
- **WHEN** a client sends `DELETE /api/documents/:id` with a non-existent ID
- **THEN** the system returns HTTP 404

---

### Requirement: Serve raw file
The system SHALL serve the stored file binary via `GET /api/documents/:id/file` for use in the GUI preview.

#### Scenario: PDF file served
- **WHEN** a client requests `GET /api/documents/:id/file` for a document with `mime_type: "application/pdf"`
- **THEN** the system returns the PDF binary with `Content-Type: application/pdf`

#### Scenario: File path is resolved from DB only
- **WHEN** the system serves a file
- **THEN** the file path is resolved exclusively from the stored DB record — no user-supplied path is used

---

### Requirement: Health check
The system SHALL expose `GET /health` returning `{"status": "ok"}` when the service is running.

#### Scenario: Service healthy
- **WHEN** a client sends `GET /health`
- **THEN** the system returns HTTP 200 with `{"status": "ok"}`

