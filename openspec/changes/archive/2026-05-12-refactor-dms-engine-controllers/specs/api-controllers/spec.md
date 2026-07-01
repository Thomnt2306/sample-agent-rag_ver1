## ADDED Requirements

### Requirement: Documents REST API implemented as ASP.NET Core controller
The system SHALL expose all document management endpoints through a `DocumentsController` class decorated with `[ApiController]` and `[Route("api/documents")]`, replacing the minimal API extension method pattern.

#### Scenario: Health endpoint returns OK
- **WHEN** a `GET /health` request is received
- **THEN** the controller returns HTTP 200 with `{ "status": "ok" }`

#### Scenario: Upload document
- **WHEN** a `POST /api/documents` multipart form request with a `file` field is received
- **THEN** the controller saves the file, creates a document record with `status: "pending"`, fires OCR processing, and returns HTTP 201 with the document JSON

#### Scenario: Upload rejected for unsupported MIME type
- **WHEN** a `POST /api/documents` request is received with a file whose MIME type is not in the allowed list
- **THEN** the controller returns HTTP 400 with `{ "error": "unsupported_file_type" }`

#### Scenario: List documents with optional filters
- **WHEN** a `GET /api/documents` request is received with optional `status`, `doc_type`, `limit`, `offset` query parameters
- **THEN** the controller returns HTTP 200 with `{ "items": [...], "total": N, "limit": N, "offset": N }`

#### Scenario: Get single document
- **WHEN** a `GET /api/documents/{id}` request is received for an existing document
- **THEN** the controller returns HTTP 200 with the document JSON

#### Scenario: Get non-existent document
- **WHEN** a `GET /api/documents/{id}` request is received for an id that does not exist
- **THEN** the controller returns HTTP 404 with `{ "error": "not_found" }`

#### Scenario: Search documents
- **WHEN** a `GET /api/documents/search?q=<query>` request is received
- **THEN** the controller returns HTTP 200 with `{ "results": [...], "total": N }`

#### Scenario: Patch document fields
- **WHEN** a `PATCH /api/documents/{id}` request with a JSON body is received
- **THEN** the controller updates allowed fields (`doc_type`, `status`, `entities`, `metadata`, `trigger_ocr`) and returns HTTP 200 with the updated document

#### Scenario: Delete document
- **WHEN** a `DELETE /api/documents/{id}` request is received for an existing document
- **THEN** the controller deletes the file and record and returns HTTP 204

#### Scenario: Download document file
- **WHEN** a `GET /api/documents/{id}/file` request is received for an existing document
- **THEN** the controller returns the file bytes with the correct MIME type and filename
