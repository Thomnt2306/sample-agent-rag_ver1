## ADDED Requirements

### Requirement: Tạo session mới
chatbot-man SHALL cho phép authenticated user tạo session chat mới. Session SHALL có `id` (UUID v4), `user_id`, `title` (tự sinh từ tin nhắn đầu tiên hoặc do user đặt), `status` (active/archived), `llm_config_id`, `created_at`, `updated_at`.

#### Scenario: Tạo session thành công
- **WHEN** authenticated user gửi POST /api/sessions
- **THEN** hệ thống tạo session với id mới, title mặc định "New Chat", lưu vào PostgreSQL, trả về HTTP 201 với session data

#### Scenario: Auto-title từ tin nhắn đầu tiên
- **WHEN** session có tin nhắn đầu tiên từ user
- **THEN** system tự động cập nhật title của session lấy từ 5-7 từ đầu của tin nhắn user (nếu title vẫn là "New Chat")

### Requirement: Liệt kê sessions của user
chatbot-man SHALL cho phép user xem danh sách sessions của họ, sắp xếp theo `updated_at` DESC.

#### Scenario: Lấy danh sách sessions
- **WHEN** authenticated user gửi GET /api/sessions
- **THEN** trả về danh sách sessions thuộc về user đó (không lẫn sessions của user khác), sắp xếp theo updated_at DESC, HTTP 200

#### Scenario: User không thể xem sessions của người khác
- **WHEN** authenticated user gửi GET /api/sessions/{id} với session_id thuộc về user khác
- **THEN** trả về HTTP 404 (không lộ thông tin session tồn tại)

### Requirement: Lấy chi tiết session và messages
chatbot-man SHALL cho phép user lấy chi tiết session kèm toàn bộ messages (dùng để truyền cho chatbot-agent).

#### Scenario: Lấy session với messages
- **WHEN** authenticated user gửi GET /api/sessions/{id}
- **THEN** trả về session data kèm danh sách messages theo thứ tự created_at ASC, HTTP 200

### Requirement: Đổi tên và xóa session
chatbot-man SHALL cho phép user đổi tên session (PATCH) và xóa session (DELETE). Xóa session SHALL cascade xóa tất cả messages liên quan.

#### Scenario: Đổi tên session
- **WHEN** authenticated user gửi PATCH /api/sessions/{id} với `{"title": "Tên mới"}`
- **THEN** title được cập nhật, updated_at mới, trả về HTTP 200

#### Scenario: Xóa session và messages
- **WHEN** authenticated user gửi DELETE /api/sessions/{id}
- **THEN** session và tất cả messages của session đó bị xóa khỏi PostgreSQL, trả về HTTP 204

### Requirement: Lưu messages vào PostgreSQL
chatbot-man SHALL lưu tất cả messages (user, assistant, tool) vào bảng `messages` sau khi chat flow hoàn thành. Messages có: `id`, `session_id`, `role` (user/assistant/tool), `content`, `tool_calls` (JSONB), `tool_name`, `created_at`.

#### Scenario: Lưu tin nhắn user
- **WHEN** user gửi tin nhắn trong session
- **THEN** tin nhắn được lưu với role="user" trước khi gửi đến chatbot-agent

#### Scenario: Lưu tin nhắn assistant sau khi stream xong
- **WHEN** chatbot-agent kết thúc stream (event `done`)
- **THEN** chatbot-man lưu toàn bộ nội dung assistant response và tool calls vào DB với role="assistant"

#### Scenario: Cập nhật session updated_at
- **WHEN** có tin nhắn mới được lưu vào session
- **THEN** session.updated_at được cập nhật sang thời điểm hiện tại
