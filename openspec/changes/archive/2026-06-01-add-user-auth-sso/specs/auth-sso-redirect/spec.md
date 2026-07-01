## ADDED Requirements

### Requirement: dms-engine login page handles redirect_uri parameter
The dms-engine Razor Pages login page (`/Account/Login`) SHALL accept an optional `redirect_uri` query parameter. After successful authentication, if `redirect_uri` is present, the server SHALL redirect to `{redirect_uri}?token={jwt}` instead of the default post-login page.

#### Scenario: Login with redirect_uri
- **WHEN** user visits `/Account/Login?redirect_uri=http://chatbot:8020/auth/callback`
- **THEN** after successful login, server issues JWT and redirects to `http://chatbot:8020/auth/callback?token={jwt}`

#### Scenario: Login without redirect_uri
- **WHEN** user visits `/Account/Login` without redirect_uri
- **THEN** after successful login, server redirects to default page (e.g., `/`)

#### Scenario: redirect_uri to disallowed origin
- **WHEN** `redirect_uri` points to an origin not in the allowed list (`AllowedRedirectOrigins` config)
- **THEN** server returns `400 Bad Request` and does NOT issue token

### Requirement: Chatbot has /auth/callback endpoint
The chatbot backend SHALL provide `GET /auth/callback` that reads the `token` query parameter, validates it is a well-formed JWT, sets it as an `httpOnly` cookie named `dms_token`, and redirects to `/`.

#### Scenario: Valid token in callback
- **WHEN** browser hits `GET /auth/callback?token={valid_jwt}`
- **THEN** chatbot sets `Set-Cookie: dms_token={jwt}; HttpOnly; SameSite=Lax; Path=/` and redirects to `/`

#### Scenario: Missing or malformed token in callback
- **WHEN** browser hits `GET /auth/callback` without `token` or with invalid JWT
- **THEN** chatbot redirects to `/Account/Login` on dms-engine with appropriate `redirect_uri`

### Requirement: Chatbot frontend redirects unauthenticated users to dms-engine login
When the chatbot frontend detects no valid JWT cookie, it SHALL redirect the browser to `{DMS_ENGINE_URL}/Account/Login?redirect_uri={chatbot_callback_url}`.

#### Scenario: User accesses chatbot without session
- **WHEN** user visits chatbot UI with no `dms_token` cookie
- **THEN** browser is redirected to dms-engine login page with `redirect_uri=http://chatbot:8020/auth/callback`

#### Scenario: User accesses chatbot with expired JWT
- **WHEN** chatbot frontend decodes cookie and finds `exp` in the past
- **THEN** browser is redirected to dms-engine login page (same as no cookie)

### Requirement: Chatbot provides logout flow
The chatbot SHALL provide `POST /api/auth/logout` that clears the `dms_token` cookie and optionally calls `POST /api/auth/logout` on dms-engine to revoke the refresh token.

#### Scenario: User logs out from chatbot
- **WHEN** user clicks logout and browser sends `POST /api/auth/logout` with cookie
- **THEN** chatbot clears `dms_token` cookie and redirects to login page
