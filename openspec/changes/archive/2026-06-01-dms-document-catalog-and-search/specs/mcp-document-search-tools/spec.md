## ADDED Requirements

### Requirement: search_documents MCP tool
The dms-mcp server SHALL expose a `search_documents` tool that calls `GET /api/documents/search` with all filter parameters. The tool description MUST explain all available filters so the agent can decide when and how to use them.

#### Scenario: Agent searches with keyword only
- **WHEN** the agent calls `search_documents(q="nghị quyết 2025")`
- **THEN** the tool SHALL return matching documents with `doc_type`, `subject`, `issuing_org`, `issued_date`, `document_code` fields

#### Scenario: Agent searches with all filters
- **WHEN** the agent calls `search_documents(q="quy định", doc_type="nghi_quyet", retention_period="permanent", issued_from="2025-01-01")`
- **THEN** the tool SHALL forward all parameters to the API and return filtered results

#### Scenario: Tool error is actionable
- **WHEN** the DMS Engine is unreachable
- **THEN** the tool SHALL return `{ "status": "error", "reason": "...", "suggestion": "Check DMS Engine is running" }` (not raise exception)

### Requirement: list_document_types MCP tool
The dms-mcp server SHALL expose a `list_document_types` tool (readOnly) calling the public `/api/document-types/active` endpoint (no auth required). Returns all active document types with `code` and `name`. The agent SHOULD call this before using `doc_type` code in filter calls when the user refers to a type by name.

#### Scenario: Agent resolves type name to code
- **WHEN** user says "tìm nghị quyết" and agent calls `list_document_types()`
- **THEN** the tool SHALL return `[{ "code": "nghi_quyet", "name": "Nghị quyết" }, ...]`

#### Scenario: Cached result acceptable
- **WHEN** `list_document_types` is called multiple times in a session
- **THEN** the tool MAY return cached data without making a new HTTP call (cache TTL ≥ 60 seconds)

### Requirement: update_document_metadata accepts TT02/2019 fields
The existing `update_document_metadata` tool SHALL be updated to accept and forward 7 new optional fields plus `doc_type` (code): `doc_type`, `dossier_code`, `document_code`, `doc_number`, `issued_date`, `issuing_org`, `subject`, `retention_period`.

#### Scenario: Agent updates subject and issued_date
- **WHEN** agent calls `update_document_metadata(document_id="...", subject="Quy định về...", issued_date="2025-03-15")`
- **THEN** the tool SHALL PATCH the document and return the updated record

#### Scenario: Agent can set doc_type by code
- **WHEN** agent wants to set type to "Nghị quyết"
- **THEN** the tool description MUST indicate agent should call `list_document_types` first to get the correct `code`, then pass `doc_type="nghi_quyet"`

### Requirement: list_pending_documents updated with new filters
The existing `list_pending_documents` tool SHALL accept additional optional parameters: `doc_type` (code string replacing UUID approach), `issuing_org`, `retention_period`, `issued_from`, `issued_to`.

#### Scenario: Filter pending by document type code
- **WHEN** agent calls `list_pending_documents(doc_type="nghi_quyet")`
- **THEN** the tool SHALL return only pending documents with `doc_type = "nghi_quyet"`

### Requirement: Tools forward bearer token
All new and updated tools SHALL read the bearer token from MCP HTTP request context and forward it to dms-engine API calls, consistent with existing token forwarding behavior.

#### Scenario: Authenticated tool call
- **WHEN** an MCP client calls `search_documents` with `Authorization: Bearer <token>` header
- **THEN** the tool SHALL include that token in the `GET /api/documents/search` HTTP request to dms-engine
