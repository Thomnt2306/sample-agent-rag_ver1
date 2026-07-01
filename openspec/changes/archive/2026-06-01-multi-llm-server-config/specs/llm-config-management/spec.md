## ADDED Requirements

### Requirement: LLM config storage
Hệ thống SHALL lưu danh sách cấu hình LLM server trong bảng `llm_configs` của SQLite DB. Mỗi config bao gồm: `id` (UUID), `name` (tên hiển thị), `base_url`, `api_key`, `model_name`, `is_active` (0 hoặc 1), `created_at`, `updated_at`.

#### Scenario: DB init creates llm_configs table
- **WHEN** ứng dụng khởi động và `init_db()` được gọi
- **THEN** bảng `llm_configs` tồn tại trong DB với đúng schema

#### Scenario: Seed from env vars on first startup
- **WHEN** `init_db()` hoàn thành và bảng `llm_configs` rỗng
- **THEN** hệ thống tự tạo 1 config từ env vars (`LLM_BASE_URL`, `LLM_API_KEY`, `LLM_MODEL`) với `is_active=1`

### Requirement: LLM config CRUD API
Hệ thống SHALL cung cấp REST API để tạo, đọc, cập nhật và xóa cấu hình LLM.

#### Scenario: Create config
- **WHEN** client gửi `POST /api/llm-configs` với body `{name, base_url, api_key, model_name}`
- **THEN** server trả về 201 với config vừa tạo (api_key masked)

#### Scenario: List configs
- **WHEN** client gửi `GET /api/llm-configs`
- **THEN** server trả về 200 với danh sách tất cả configs, api_key masked (chỉ hiển thị 4 ký tự cuối)

#### Scenario: Update config
- **WHEN** client gửi `PUT /api/llm-configs/{id}` với body chứa các field cần cập nhật
- **THEN** server trả về 200 với config đã cập nhật

#### Scenario: Delete config
- **WHEN** client gửi `DELETE /api/llm-configs/{id}`
- **THEN** server trả về 204; config bị xóa khỏi DB

#### Scenario: Delete active config
- **WHEN** client gửi `DELETE /api/llm-configs/{id}` và config đó đang `is_active=1`
- **THEN** server trả về 400 với error message "Cannot delete the active config"

#### Scenario: Config not found
- **WHEN** client gửi request với `id` không tồn tại
- **THEN** server trả về 404

### Requirement: Active LLM config selection
Hệ thống SHALL cho phép chọn đúng 1 config làm active tại bất kỳ thời điểm nào.

#### Scenario: Set active config
- **WHEN** client gửi `POST /api/llm-configs/{id}/activate`
- **THEN** server đặt `is_active=1` cho config đó và `is_active=0` cho tất cả configs còn lại, trả về 200

#### Scenario: Only one config is active at a time
- **WHEN** một config được activate
- **THEN** không còn config nào khác có `is_active=1` trong DB

### Requirement: Backend uses active config for LLM calls
Hệ thống SHALL đọc active config từ DB để tạo LLM client cho mỗi chat request.

#### Scenario: Active config used for chat
- **WHEN** user gửi tin nhắn chat và có 1 config `is_active=1` trong DB
- **THEN** backend dùng `base_url`, `api_key`, `model_name` của active config đó để tạo `ChatOpenAI`

#### Scenario: Fallback to env vars when no active config
- **WHEN** user gửi tin nhắn chat và không có config nào `is_active=1` trong DB
- **THEN** backend fallback về giá trị từ env vars (`config.py`)

### Requirement: LLM config management UI
Giao diện Settings SHALL hiển thị danh sách LLM configs và cho phép thêm, sửa, xóa, chọn active.

#### Scenario: View configs in Settings
- **WHEN** user mở Settings panel
- **THEN** danh sách LLM configs hiển thị, config active được đánh dấu rõ ràng

#### Scenario: Add new config via UI
- **WHEN** user điền form (name, url, api_key, model) và nhấn Save
- **THEN** config mới xuất hiện trong danh sách

#### Scenario: Set active via UI
- **WHEN** user nhấn nút "Set Active" trên 1 config
- **THEN** config đó được đánh dấu active, config cũ bỏ đánh dấu active

#### Scenario: Delete config via UI
- **WHEN** user nhấn Delete trên 1 config không phải active
- **THEN** config bị xóa khỏi danh sách sau khi confirm
