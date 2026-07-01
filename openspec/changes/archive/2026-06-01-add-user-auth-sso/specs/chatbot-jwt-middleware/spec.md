## ADDED Requirements

### Requirement: All chat API routes require valid JWT
The chatbot FastAPI application SHALL enforce JWT authentication on all routes under `/api/sessions/*` and `/api/chat/*` (excluding `/api/auth/*` and health endpoints). Requests without a valid JWT SHALL receive `401` with a redirect hint.

#### Scenario: Authenticated API request
- **WHEN** client sends request with valid `dms_token` cookie or `Authorization: Bearer {jwt}` header
- **THEN** request is processed normally; user context (`user_id`, `email`, `roles`) is available in request state

#### Scenario: Missing token
- **WHEN** client sends API request without cookie or Authorization header
- **THEN** system returns `401` with body `{"error": "unauthorized", "redirect": "/auth/login"}`

#### Scenario: Expired access token
- **WHEN** client sends request with JWT where `exp` is in the past
- **THEN** system returns `401` with body `{"error": "token_expired", "redirect": "/auth/login"}`

#### Scenario: Invalid JWT signature
- **WHEN** client sends request with JWT signed with wrong secret
- **THEN** system returns `401` with `{"error": "invalid_token"}`

### Requirement: JWT validation uses shared secret
The chatbot JWT middleware SHALL validate token signatures using the `JWT_SECRET` environment variable (same secret used by dms-engine). Algorithm SHALL be HS256.

#### Scenario: Valid token from dms-engine
- **WHEN** JWT was issued by dms-engine with shared secret
- **THEN** chatbot middleware validates successfully and extracts claims

#### Scenario: Token from unknown issuer
- **WHEN** JWT was signed with a different secret
- **THEN** middleware rejects with `401`

### Requirement: User context injected into request state
After successful validation, the middleware SHALL inject `user_id` (from `sub` claim), `email`, `name`, and `roles` list into the request state for downstream handlers.

#### Scenario: User context available in route handler
- **WHEN** authenticated request reaches a route handler
- **THEN** handler can access `request.state.user_id`, `request.state.email`, `request.state.roles`

### Requirement: SSE streaming routes handle auth at connection time
For SSE streaming endpoints (`POST /api/sessions/{id}/chat`), JWT validation SHALL occur at the time of the initial HTTP request. If token is valid at connection time, the stream proceeds regardless of subsequent token expiry during streaming.

#### Scenario: Valid token at SSE start
- **WHEN** client initiates SSE stream with valid JWT
- **THEN** entire stream proceeds to completion; token is not re-validated mid-stream

#### Scenario: Invalid token at SSE start
- **WHEN** client initiates SSE stream with expired or invalid JWT
- **THEN** system returns `401` immediately, no stream is started
