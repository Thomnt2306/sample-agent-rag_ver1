## ADDED Requirements

### Requirement: Login endpoint issues JWT
dms-engine SHALL provide `POST /api/auth/login` that accepts `{email, password}` and returns an Access Token (JWT, HS256, 60-minute TTL) and a Refresh Token (opaque string, 7-day TTL stored in DB).

#### Scenario: Successful login
- **WHEN** client sends `POST /api/auth/login` with valid `{email, password}`
- **THEN** system returns `200` with `{access_token, refresh_token, expires_in: 3600, token_type: "Bearer"}`

#### Scenario: Invalid credentials
- **WHEN** client sends `POST /api/auth/login` with wrong email or password
- **THEN** system returns `401` with `{error: "invalid_credentials"}`; no token is issued

#### Scenario: Inactive user
- **WHEN** a deactivated user attempts login
- **THEN** system returns `401` with `{error: "account_disabled"}`

### Requirement: JWT contains standard claims
The issued JWT SHALL contain claims: `sub` (user GUID), `email`, `name` (display name), `roles` (array of role names), `iat`, `exp`. Algorithm SHALL be HS256 with shared secret from `Jwt:Secret` configuration.

#### Scenario: JWT claim validation
- **WHEN** a client decodes a valid JWT issued by dms-engine
- **THEN** the payload contains `sub`, `email`, `name`, `roles[]`, `iat`, `exp`

### Requirement: Refresh token endpoint
dms-engine SHALL provide `POST /api/auth/refresh` that accepts `{refresh_token}` and returns a new Access Token (and optionally a new Refresh Token).

#### Scenario: Valid refresh token
- **WHEN** client sends `POST /api/auth/refresh` with a valid, non-expired, non-revoked refresh token
- **THEN** system returns `200` with a new `{access_token, expires_in: 3600}`

#### Scenario: Expired or revoked refresh token
- **WHEN** client sends `POST /api/auth/refresh` with expired or revoked token
- **THEN** system returns `401` with `{error: "invalid_refresh_token"}`

### Requirement: Current user info endpoint
dms-engine SHALL provide `GET /api/auth/me` (requires valid Bearer token) returning the authenticated user's profile.

#### Scenario: Authenticated request
- **WHEN** client sends `GET /api/auth/me` with valid Bearer token
- **THEN** system returns `200` with `{id, email, name, roles[]}`

#### Scenario: Unauthenticated request
- **WHEN** client sends `GET /api/auth/me` without token
- **THEN** system returns `401`

### Requirement: Logout endpoint
dms-engine SHALL provide `POST /api/auth/logout` (requires Bearer token) that revokes the current refresh token.

#### Scenario: Successful logout
- **WHEN** authenticated client sends `POST /api/auth/logout` with `{refresh_token}`
- **THEN** system marks the refresh token as revoked in DB, returns `204`

### Requirement: All document API endpoints require authentication
All endpoints under `/api/documents/*` SHALL require a valid JWT Bearer token. Requests without a valid token SHALL be rejected with `401`.

#### Scenario: Unauthenticated document API request
- **WHEN** client sends any request to `/api/documents/*` without Authorization header
- **THEN** system returns `401 Unauthorized`

#### Scenario: Authenticated document API request
- **WHEN** client sends request to `/api/documents/*` with valid `Authorization: Bearer {jwt}`
- **THEN** system processes the request normally
