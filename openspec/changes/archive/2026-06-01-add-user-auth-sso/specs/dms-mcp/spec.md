## MODIFIED Requirements

### Requirement: Provide MCP server with document tools
The system SHALL provide a FastMCP server at `src/dms-mcp/` that exposes DMS Engine functionality as MCP tools. The server SHALL support both `stdio` transport (for local dev and VS Code) and `Streamable-HTTP` transport at `http://dms-mcp:8011/mcp` (for Docker deployment). All tools SHALL communicate with DMS Engine via HTTP using the `DMS_ENGINE_URL` environment variable (default `http://dms-engine:8080`). When running with Streamable-HTTP transport, each tool call SHALL forward the user's `Authorization: Bearer {token}` header to all dms-engine API calls. When running with stdio transport or when no Authorization header is present, tools SHALL fall back to the `DMS_SERVICE_TOKEN` environment variable if set.

#### Scenario: Server starts with stdio transport
- **WHEN** the server is launched without HTTP flag
- **THEN** it listens on stdin/stdout using MCP stdio protocol

#### Scenario: Server starts with HTTP transport
- **WHEN** the server is launched with `--transport streamable-http` or via Docker
- **THEN** it listens at `http://0.0.0.0:8011/mcp` using Streamable-HTTP transport

#### Scenario: DMS Engine unreachable
- **WHEN** a tool is called and DMS Engine is not reachable
- **THEN** the tool returns `isError: true` with a human-readable message describing the connection failure

#### Scenario: Tool call with user Bearer token forwarded
- **WHEN** MCP HTTP client sends a tool call with `Authorization: Bearer {user_jwt}` header
- **THEN** the corresponding dms-engine API call includes the same `Authorization: Bearer {user_jwt}` header

#### Scenario: Tool call without user Bearer token, service token configured
- **WHEN** MCP call has no Authorization header and `DMS_SERVICE_TOKEN` env var is set
- **THEN** dms-engine API call uses `Authorization: Bearer {DMS_SERVICE_TOKEN}`
