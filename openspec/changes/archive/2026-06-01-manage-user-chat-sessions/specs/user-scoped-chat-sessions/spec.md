## ADDED Requirements

### Requirement: Session creation associates user identity
Khi tạo phiên chat mới, hệ thống SHALL tự động gán `user_id` từ JWT claim `sub` của người dùng đang đăng nhập. Client không được phép cung cấp hoặc ghi đè `user_id`.

#### Scenario: Authenticated user creates a session
- **WHEN** authenticated user calls `POST /api/sessions`
- **THEN** system creates session with `user_id` equal to the `sub` claim from the user's JWT
- **AND** response body does NOT expose `user_id` field

#### Scenario: Unauthenticated request is rejected
- **WHEN** request without valid JWT calls `POST /api/sessions`
- **THEN** system returns HTTP 401 before reaching session logic

---

### Requirement: Session list is scoped to authenticated user
Hệ thống SHALL chỉ trả về các phiên chat thuộc về người dùng đang đăng nhập khi gọi `GET /api/sessions`.

#### Scenario: User sees only their own sessions
- **WHEN** user A calls `GET /api/sessions`
- **THEN** response contains only sessions where `user_id` matches user A's `sub`
- **AND** sessions belonging to user B are NOT included

#### Scenario: Empty list for new user
- **WHEN** a user with no prior sessions calls `GET /api/sessions`
- **THEN** response is an empty array `[]`

---

### Requirement: Session detail access is owner-only
Hệ thống SHALL chỉ cho phép truy cập, sửa tên, xóa một phiên chat nếu phiên đó thuộc về người dùng đang đăng nhập.

#### Scenario: Owner accesses their session
- **WHEN** the session owner calls `GET /api/sessions/{id}`
- **THEN** system returns the session with full message history

#### Scenario: Non-owner access returns 404
- **WHEN** user B calls `GET /api/sessions/{id}` for a session owned by user A
- **THEN** system returns HTTP 404 (not 403, to avoid information leakage)

#### Scenario: Owner renames their session
- **WHEN** the session owner calls `PATCH /api/sessions/{id}` with a new title
- **THEN** system updates the title and returns the updated session

#### Scenario: Non-owner rename returns 404
- **WHEN** user B calls `PATCH /api/sessions/{id}` for a session owned by user A
- **THEN** system returns HTTP 404

#### Scenario: Owner deletes their session
- **WHEN** the session owner calls `DELETE /api/sessions/{id}`
- **THEN** system deletes the session and all its messages (cascade)
- **AND** returns HTTP 204

#### Scenario: Non-owner delete returns 404
- **WHEN** user B calls `DELETE /api/sessions/{id}` for a session owned by user A
- **THEN** system returns HTTP 404

---

### Requirement: Chat endpoint enforces session ownership
Hệ thống SHALL từ chối gửi tin nhắn vào phiên chat không thuộc về người dùng đang đăng nhập.

#### Scenario: Owner sends message to their session
- **WHEN** the session owner calls `POST /api/sessions/{id}/chat`
- **THEN** system processes the message and streams the response

#### Scenario: Non-owner send returns 404
- **WHEN** user B calls `POST /api/sessions/{id}/chat` for a session owned by user A
- **THEN** system returns HTTP 404 without processing the message

---

### Requirement: Database migration preserves existing data
Hệ thống SHALL thực hiện migration thêm cột `user_id` vào bảng `sessions` một cách idempotent khi khởi động, không làm mất dữ liệu hiện có.

#### Scenario: Migration runs on first startup after change
- **WHEN** server starts with existing DB that lacks `user_id` column
- **THEN** system adds `user_id TEXT NOT NULL DEFAULT 'anonymous'` column without error
- **AND** existing sessions remain accessible

#### Scenario: Migration is idempotent on subsequent startups
- **WHEN** server restarts after migration already ran
- **THEN** no error is raised and no duplicate column is created
