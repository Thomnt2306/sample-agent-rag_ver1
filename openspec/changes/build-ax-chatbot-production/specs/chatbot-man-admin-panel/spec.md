## ADDED Requirements

### Requirement: User management trong admin panel
chatbot-man SHALL cung cấp admin UI để xem, tạo, cập nhật, và vô hiệu hóa (không xóa vĩnh viễn) user accounts.

#### Scenario: Admin xem danh sách users
- **WHEN** admin truy cập /admin/users
- **THEN** hiển thị bảng danh sách users với email, role, trạng thái, ngày tạo, số sessions

#### Scenario: Admin vô hiệu hóa user
- **WHEN** admin click "Deactivate" cho một user
- **THEN** user bị set is_active=false, mọi JWT của user đó đều bị revoke (thông qua revoke all refresh tokens)

#### Scenario: Admin reset password user
- **WHEN** admin click "Reset Password" cho một user và nhập password mới
- **THEN** password_hash được cập nhật, mọi refresh tokens của user đó bị revoke

### Requirement: Session oversight trong admin panel
chatbot-man SHALL cung cấp admin UI để xem sessions của tất cả users, với khả năng filter theo user, status, date range.

#### Scenario: Admin xem tất cả sessions
- **WHEN** admin truy cập /admin/sessions
- **THEN** hiển thị bảng sessions của tất cả users, có filter theo user_id, status, created_at range

#### Scenario: Admin xem messages của một session
- **WHEN** admin click vào session trong admin panel
- **THEN** hiển thị chi tiết session kèm messages (read-only view)

### Requirement: LLM configuration management trong admin panel
chatbot-man SHALL cung cấp admin UI đầy đủ để quản lý LLM configurations: tạo, sửa, xóa, set default, test connection.

#### Scenario: Test connection cho LLM config
- **WHEN** admin click "Test Connection" cho một LLM config
- **THEN** chatbot-man gửi thử request đến LLM API, hiển thị kết quả OK hoặc error message cụ thể

#### Scenario: Xem LLM config hiển thị api_key masked
- **WHEN** admin xem danh sách LLM configs
- **THEN** api_key hiển thị dạng "sk-****...****" (chỉ 4 ký tự đầu và cuối)

### Requirement: System health dashboard
chatbot-man SHALL cung cấp admin dashboard hiển thị trạng thái health của toàn bộ hệ thống.

#### Scenario: Admin xem health dashboard
- **WHEN** admin truy cập /admin/health
- **THEN** hiển thị trạng thái của chatbot-man DB (PostgreSQL), chatbot-agent, dms-mcp, dms-engine với color indicators (green/yellow/red)

#### Scenario: Health dashboard refresh
- **WHEN** admin ở trang /admin/health
- **THEN** dữ liệu được refresh tự động mỗi 30 giây

### Requirement: Audit log xem trong admin
chatbot-man SHALL ghi audit log cho các hành động quan trọng (user create/deactivate, llm-config changes, admin login) và cho phép admin xem audit log với filter.

#### Scenario: Ghi audit log khi admin tạo user
- **WHEN** admin tạo user mới
- **THEN** audit_logs ghi entry với user_id (admin), action="user.create", resource_id (new user id), created_at

#### Scenario: Admin xem audit logs
- **WHEN** admin truy cập /admin/audit-logs
- **THEN** hiển thị danh sách audit logs với pagination, filter theo action type và date range
