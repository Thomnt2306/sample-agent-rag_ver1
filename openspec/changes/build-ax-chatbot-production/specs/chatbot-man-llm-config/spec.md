## ADDED Requirements

### Requirement: CRUD LLM configurations
chatbot-man SHALL cho phép admin tạo, đọc, cập nhật, xóa LLM configurations. Mỗi config có: `id`, `name`, `base_url`, `model`, `api_key` (encrypted), `temperature`, `max_tokens`, `is_default`, `created_by`, `created_at`.

#### Scenario: Admin tạo LLM config mới
- **WHEN** admin gửi POST /api/llm-configs với name, base_url, model, api_key, temperature
- **THEN** config được lưu vào PostgreSQL với api_key được encrypt at rest, trả về HTTP 201

#### Scenario: Lấy danh sách LLM configs
- **WHEN** authenticated user gửi GET /api/llm-configs
- **THEN** trả về danh sách configs (api_key được mask, chỉ hiển thị 4 ký tự đầu), HTTP 200

#### Scenario: Cập nhật LLM config
- **WHEN** admin gửi PATCH /api/llm-configs/{id} với các trường cần thay đổi
- **THEN** config được cập nhật, trả về HTTP 200 với data mới

#### Scenario: Xóa LLM config
- **WHEN** admin gửi DELETE /api/llm-configs/{id} và config không phải is_default
- **THEN** config bị xóa, trả về HTTP 204

#### Scenario: Không thể xóa default config
- **WHEN** admin gửi DELETE /api/llm-configs/{id} với config là is_default
- **THEN** trả về HTTP 409 "Cannot delete default LLM config"

### Requirement: Đặt LLM config mặc định
chatbot-man SHALL cho phép admin đặt một config làm default cho toàn hệ thống. Chỉ một config được là `is_default` tại một thời điểm.

#### Scenario: Đặt config mới làm default
- **WHEN** admin gửi POST /api/llm-configs/{id}/set-default
- **THEN** config cũ có is_default=true bị set false, config mới set true, trả về HTTP 200

### Requirement: Session sử dụng LLM config
Mỗi session SHALL liên kết với một `llm_config_id`. Khi tạo session, SHALL dùng default config nếu không chỉ định. chatbot-man SHALL truyền llm_config (bao gồm api_key đã decrypt) đến chatbot-agent theo từng request.

#### Scenario: Session dùng default config khi tạo
- **WHEN** user tạo session mới mà không chỉ định llm_config_id
- **THEN** session được gán llm_config_id của config có is_default=true

#### Scenario: chatbot-man truyền config đến chatbot-agent
- **WHEN** chatbot-man gửi request đến chatbot-agent /chat
- **THEN** request body bao gồm llm_config object với base_url, model, api_key (decrypted), temperature, max_tokens

### Requirement: User thay đổi LLM config cho session
chatbot-man SHALL cho phép user thay đổi llm_config cho session của họ (chuyển sang dùng model khác).

#### Scenario: User đổi config cho session
- **WHEN** user gửi PATCH /api/sessions/{id} với `{"llm_config_id": "<uuid>"}`
- **THEN** session.llm_config_id được cập nhật, các tin nhắn tiếp theo dùng config mới

#### Scenario: Chỉ định config không tồn tại
- **WHEN** user gửi PATCH /api/sessions/{id} với llm_config_id không tồn tại
- **THEN** trả về HTTP 404 "LLM config not found"
