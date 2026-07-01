## MODIFIED Requirements

### Requirement: search_documents tool accepts signer parameter
The `search_documents` MCP tool SHALL accept an optional `signer` parameter (string, nullable). When provided it SHALL be passed to the `GET /api/documents/search` API as `signer`.

#### Scenario: Tool call with signer parameter forwards to API
- **WHEN** the MCP tool is called with `signer="Nguyễn Văn A"`
- **THEN** the API request includes `signer=Nguyễn Văn A` as a query parameter

### Requirement: search_documents tool removes search_mode parameter
The `search_documents` MCP tool SHALL NOT expose a `search_mode` parameter. The `client.search_documents` function SHALL NOT send `search_mode` to the API.

#### Scenario: Tool call succeeds without search_mode
- **WHEN** the MCP tool is called with only `q="test"`
- **THEN** the API call is made without `search_mode` in the query string and results are returned
