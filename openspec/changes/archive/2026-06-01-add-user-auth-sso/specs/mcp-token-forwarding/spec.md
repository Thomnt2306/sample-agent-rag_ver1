## ADDED Requirements

### Requirement: All dms-mcp tool calls forward Bearer token to dms-engine
Every dms-mcp tool handler that calls dms-engine API SHALL extract the `Authorization` header from the incoming MCP HTTP request and pass it as a `bearer_token` parameter to the corresponding `client.py` function.

#### Scenario: MCP call with user Bearer token
- **WHEN** chatbot agent sends MCP tool call with `Authorization: Bearer {user_jwt}` header
- **THEN** dms-mcp extracts the token and passes it to `client.py`; dms-engine receives `Authorization: Bearer {user_jwt}`

#### Scenario: dms-engine receives correct user identity
- **WHEN** dms-mcp forwards user JWT to dms-engine
- **THEN** dms-engine audit log records the action under the user's identity (not a service account)

### Requirement: client.py functions accept optional bearer_token parameter
All functions in `dms-mcp/client.py` that make HTTP requests to dms-engine SHALL accept an optional `bearer_token: str | None = None` parameter. When provided, the value SHALL be set as `Authorization: Bearer {token}` header on the outgoing httpx request.

#### Scenario: Token provided
- **WHEN** `list_documents(bearer_token="eyJ...")` is called
- **THEN** httpx request includes `Authorization: Bearer eyJ...` header

#### Scenario: Token not provided, service account token available
- **WHEN** `list_documents()` is called without token and `DMS_SERVICE_TOKEN` env var is set
- **THEN** httpx request includes `Authorization: Bearer {DMS_SERVICE_TOKEN}`

#### Scenario: Token not provided, no service account token
- **WHEN** `list_documents()` is called without token and `DMS_SERVICE_TOKEN` is not set
- **THEN** httpx request is sent without Authorization header (dms-engine returns `401`, raised as `DmsApiError`)

### Requirement: Token is not stored globally or shared between requests
Each dms-mcp tool invocation SHALL use the token from its own request context. The token SHALL NOT be stored in module-level variables or shared between concurrent requests.

#### Scenario: Concurrent requests from different users
- **WHEN** two users simultaneously invoke dms-mcp tools with different tokens
- **THEN** each request uses only its own token; no token leakage between users

### Requirement: Fallback to DMS_SERVICE_TOKEN for stdio transport
When dms-mcp runs with stdio transport (no HTTP request context, e.g., VS Code MCP extension), there is no Bearer token from an HTTP header. In this case, dms-mcp SHALL fall back to `DMS_SERVICE_TOKEN` environment variable.

#### Scenario: stdio transport with service token configured
- **WHEN** dms-mcp runs in stdio mode and `DMS_SERVICE_TOKEN` is set
- **THEN** all client.py calls use `DMS_SERVICE_TOKEN` as Bearer token

#### Scenario: stdio transport without service token
- **WHEN** dms-mcp runs in stdio mode and `DMS_SERVICE_TOKEN` is not set
- **THEN** tool calls proceed without Authorization header; errors from dms-engine are propagated as `DmsApiError`
