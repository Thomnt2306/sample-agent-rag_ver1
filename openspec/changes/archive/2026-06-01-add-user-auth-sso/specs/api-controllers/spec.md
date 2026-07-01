## MODIFIED Requirements

### Requirement: Documents REST API implemented as ASP.NET Core controller
The system SHALL expose all document management endpoints through a `DocumentsController` class decorated with `[ApiController]`, `[Route("api/documents")]`, and `[Authorize]`. All `/api/documents/*` endpoints SHALL require a valid JWT Bearer token. The `/health` endpoint SHALL remain public (`[AllowAnonymous]`). Requests without a valid token SHALL receive `401 Unauthorized`.

#### Scenario: Health endpoint returns OK
- **WHEN** a `GET /health` request is received (no authentication required)
- **THEN** the controller returns HTTP 200 with `{ "status": "ok" }`

#### Scenario: Upload document — authenticated
- **WHEN** an authenticated `POST /api/documents` multipart form request with a `file` field is received
- **THEN** the controller saves the file, creates a document record with `status: "pending"`, fires OCR processing, and returns HTTP 201 with the document JSON

#### Scenario: Upload document — unauthenticated
- **WHEN** `POST /api/documents` is received without Authorization header
- **THEN** the controller returns HTTP 401 Unauthorized

#### Scenario: Upload rejected for unsupported MIME type
- **WHEN** an authenticated `POST /api/documents` request is received with a file whose MIME type is not in the allowed list
- **THEN** the controller returns HTTP 400 with `{ "error": "unsupported_file_type" }`

#### Scenario: List documents with optional filters — authenticated
- **WHEN** an authenticated `GET /api/documents` request is received with optional `status`, `doc_type`, `limit`, `offset` query parameters
- **THEN** the controller returns HTTP 200 with `{ "items": [...], "total": N, "limit": N, "offset": N }`

#### Scenario: List documents — unauthenticated
- **WHEN** `GET /api/documents` is received without Authorization header
- **THEN** the controller returns HTTP 401 Unauthorized
