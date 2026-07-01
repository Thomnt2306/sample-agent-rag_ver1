## ADDED Requirements

### Requirement: Layout chat với session sidebar
chatbot-man SHALL cung cấp giao diện chat với layout hai cột: sidebar trái hiển thị danh sách sessions, phần chính hiển thị messages của session đang active.

#### Scenario: Hiển thị danh sách sessions trong sidebar
- **WHEN** user mở chat UI
- **THEN** sidebar hiển thị danh sách sessions của user sắp xếp theo updated_at DESC, mỗi session có title và timestamp

#### Scenario: Chuyển session
- **WHEN** user click vào session trong sidebar
- **THEN** phần chính load và hiển thị messages của session đó, session đang active được highlight

#### Scenario: Tạo session mới từ UI
- **WHEN** user click nút "+ New Chat"
- **THEN** session mới được tạo, chuyển đến session đó với message area trống

### Requirement: Gửi tin nhắn và nhận streaming response
chatbot-man SHALL cho phép user nhập và gửi tin nhắn, hiển thị response của assistant theo kiểu streaming (token-by-token) qua SSE.

#### Scenario: Gửi tin nhắn
- **WHEN** user nhập nội dung và click Gửi hoặc nhấn Enter
- **THEN** tin nhắn user xuất hiện ngay trong UI, input bị clear, nút Gửi disabled trong khi chờ

#### Scenario: Hiển thị streaming response
- **WHEN** chatbot-agent stream về tokens
- **THEN** tin nhắn assistant xuất hiện dần dần theo từng token, có typing indicator trong khi chờ

#### Scenario: Hoàn thành stream
- **WHEN** chatbot-agent gửi event `done`
- **THEN** tin nhắn assistant hoàn chỉnh, nút Gửi được re-enable

#### Scenario: Xử lý error từ agent
- **WHEN** chatbot-agent gửi event `error`
- **THEN** hiển thị thông báo lỗi inline với nội dung error message, cho phép user thử lại

### Requirement: Hiển thị tool calls dạng collapsible
chatbot-man SHALL hiển thị tool call events trong message thread dưới dạng collapsible element. Mặc định thu gọn, click để expand xem args và result.

#### Scenario: Hiển thị tool call collapsed
- **WHEN** agent thực hiện tool call
- **THEN** hiển thị `▸ [tool] <tool_name>` inline trong message thread, collapsed mặc định

#### Scenario: Expand tool call để xem chi tiết
- **WHEN** user click vào tool call element
- **THEN** mở rộng hiển thị JSON args và JSON result của tool call

### Requirement: Phân biệt messages theo role
chatbot-man SHALL hiển thị messages với giao diện khác nhau cho từng role: user messages bên phải (hoặc nền khác), assistant messages bên trái, tool calls hiển thị đặc biệt.

#### Scenario: User message alignment
- **WHEN** message có role="user"
- **THEN** hiển thị ở góc phải, nền khác màu với assistant messages

#### Scenario: Assistant message alignment
- **WHEN** message có role="assistant"
- **THEN** hiển thị ở góc trái

### Requirement: Đổi tên và xóa session từ UI
chatbot-man SHALL cho phép user đổi tên session bằng double-click vào title trong sidebar, và xóa session với confirmation dialog.

#### Scenario: Đổi tên session
- **WHEN** user double-click vào tên session trong sidebar
- **THEN** title trở thành editable input; khi user nhấn Enter, title được lưu

#### Scenario: Xóa session với xác nhận
- **WHEN** user click nút xóa session và xác nhận trong dialog
- **THEN** session và messages bị xóa, sidebar cập nhật, chuyển sang session khác hoặc trang trống

### Requirement: Settings panel — đổi LLM config
chatbot-man SHALL cho phép user xem và thay đổi LLM configuration đang dùng cho session hiện tại qua settings panel.

#### Scenario: Mở settings panel
- **WHEN** user click icon Settings
- **THEN** panel mở ra hiển thị LLM config hiện tại của session (base_url, model)

#### Scenario: Thay đổi LLM config
- **WHEN** user chọn config khác từ dropdown và lưu
- **THEN** session.llm_config_id được cập nhật, tin nhắn tiếp theo dùng config mới
