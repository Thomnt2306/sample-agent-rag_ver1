## ADDED Requirements

### Requirement: Đăng ký tài khoản
chatbot-man SHALL cho phép admin tạo tài khoản user mới qua admin panel. Self-registration SHALL bị tắt theo mặc định (cần cấu hình để bật).

#### Scenario: Admin tạo user mới
- **WHEN** admin gửi POST /api/admin/users với email, password, role (user/admin)
- **THEN** user được tạo trong PostgreSQL với password_hash (bcrypt), trả về HTTP 201 với user data (không có password)

#### Scenario: Email đã tồn tại
- **WHEN** admin tạo user với email đã tồn tại trong hệ thống
- **THEN** trả về HTTP 409 với thông báo "Email already exists"

### Requirement: Đăng nhập và nhận JWT token
chatbot-man SHALL cho phép user đăng nhập qua `POST /auth/login` với email/password. Nếu hợp lệ, SHALL trả về JWT access token (15 phút) và refresh token (7 ngày).

#### Scenario: Đăng nhập thành công
- **WHEN** user gửi POST /auth/login với email và password đúng
- **THEN** trả về HTTP 200 với `{"access_token": "...", "refresh_token": "...", "expires_in": 900}`

#### Scenario: Đăng nhập sai credentials
- **WHEN** user gửi POST /auth/login với password sai
- **THEN** trả về HTTP 401, không tiết lộ email có tồn tại hay không

#### Scenario: Tài khoản bị khóa sau nhiều lần thất bại
- **WHEN** user đăng nhập sai quá 5 lần trong 15 phút
- **THEN** tài khoản bị lock 15 phút, trả về HTTP 429 với thông báo rõ ràng

### Requirement: Refresh access token
chatbot-man SHALL cho phép client dùng refresh token để lấy access token mới mà không cần đăng nhập lại.

#### Scenario: Refresh token hợp lệ
- **WHEN** client gửi POST /auth/refresh với refresh token còn hạn
- **THEN** trả về HTTP 200 với access token mới và refresh token mới (rotation)

#### Scenario: Refresh token hết hạn hoặc không hợp lệ
- **WHEN** client gửi POST /auth/refresh với token hết hạn hoặc đã bị revoke
- **THEN** trả về HTTP 401, client phải đăng nhập lại

### Requirement: RBAC — phân quyền admin và user
chatbot-man SHALL implement role-based access control với hai roles: `admin` và `user`. Admin có thể truy cập tất cả endpoints. User chỉ có thể quản lý sessions và messages của chính họ.

#### Scenario: User truy cập admin endpoint
- **WHEN** user với role="user" gửi request đến /api/admin/*
- **THEN** trả về HTTP 403 Forbidden

#### Scenario: Admin xem sessions của bất kỳ user
- **WHEN** admin gửi GET /api/admin/sessions với query `user_id`
- **THEN** trả về danh sách sessions của user đó, HTTP 200

### Requirement: Bảo vệ API bằng JWT middleware
Tất cả API endpoints (trừ /auth/login, /auth/refresh, /health) SHALL yêu cầu JWT access token hợp lệ trong Authorization header (`Bearer <token>`).

#### Scenario: Request có JWT hợp lệ
- **WHEN** client gửi request với Authorization: Bearer <valid_token>
- **THEN** request được xử lý bình thường

#### Scenario: Request thiếu hoặc JWT không hợp lệ
- **WHEN** client gửi request không có Authorization header hoặc token invalid/expired
- **THEN** trả về HTTP 401 Unauthorized

### Requirement: Đăng xuất và revoke token
chatbot-man SHALL cho phép user đăng xuất bằng cách revoke refresh token hiện tại. Refresh token đã revoke KHÔNG SHALL được dùng lại.

#### Scenario: Đăng xuất thành công
- **WHEN** authenticated user gửi POST /auth/logout với refresh_token
- **THEN** refresh token bị đánh dấu revoked trong DB, trả về HTTP 204

#### Scenario: Dùng refresh token đã revoke
- **WHEN** client gửi POST /auth/refresh với token đã revoke
- **THEN** trả về HTTP 401
