## ADDED Requirements

### Requirement: Agent nhận và xử lý request từ chatbot-man
chatbot-agent SHALL cung cấp endpoint `POST /chat` nhận JSON với `messages` (lịch sử hội thoại đầy đủ), `llm_config` (base_url, model, api_key, temperature, max_tokens), và `max_iterations` (giới hạn vòng lặp). Agent SHALL trả về response dạng `text/event-stream` (SSE).

#### Scenario: Nhận request hợp lệ và stream response
- **WHEN** chatbot-man gửi POST /chat với messages và llm_config hợp lệ
- **THEN** chatbot-agent trả về HTTP 200 với Content-Type: text/event-stream và bắt đầu stream SSE events

#### Scenario: Thiếu trường bắt buộc
- **WHEN** chatbot-man gửi POST /chat thiếu trường `messages` hoặc `llm_config`
- **THEN** chatbot-agent trả về HTTP 422 với mô tả lỗi validation

### Requirement: SSE event types
chatbot-agent SHALL phát ra các event types chuẩn qua SSE stream: `token` (mỗi token LLM), `tool_call` (khi LLM quyết định gọi tool), `tool_result` (kết quả từ MCP tool), `done` (hoàn thành, kèm message_id), `error` (khi có lỗi không phục hồi được).

#### Scenario: Stream token theo từng phần
- **WHEN** LLM sinh ra tokens trong khi suy luận
- **THEN** chatbot-agent phát ra event `{"type": "token", "content": "<token_text>"}` cho mỗi token

#### Scenario: Phát sự kiện tool call
- **WHEN** LLM quyết định gọi một MCP tool
- **THEN** chatbot-agent phát ra event `{"type": "tool_call", "tool": "<tool_name>", "args": {...}}` trước khi thực thi

#### Scenario: Phát kết quả tool
- **WHEN** MCP tool thực thi xong
- **THEN** chatbot-agent phát ra event `{"type": "tool_result", "tool": "<tool_name>", "result": {...}}`

#### Scenario: Phát sự kiện done
- **WHEN** agent hoàn thành xử lý (LLM không còn tool call nào nữa)
- **THEN** chatbot-agent phát ra event `{"type": "done", "message_id": "<uuid>"}` và đóng stream

#### Scenario: Phát sự kiện error
- **WHEN** xảy ra lỗi không thể phục hồi (ví dụ: LLM API không phản hồi, max_iterations đạt)
- **THEN** chatbot-agent phát ra event `{"type": "error", "message": "<mô tả lỗi>"}` và đóng stream

### Requirement: LangGraph ReAct loop với giới hạn iterations
chatbot-agent SHALL chạy LangGraph ReAct graph với các nodes `call_llm` và `call_tools`. Agent SHALL đếm iterations và dừng khi đạt `max_iterations`, phát error event với thông báo rõ ràng.

#### Scenario: Dừng khi đạt max_iterations
- **WHEN** số vòng lặp LLM-tool đạt giá trị `max_iterations` (mặc định 10)
- **THEN** agent dừng loop, phát event `{"type": "error", "message": "Max iterations reached"}` và đóng stream

#### Scenario: Kết thúc tự nhiên khi LLM không gọi tool
- **WHEN** LLM trả về response mà không có tool calls
- **THEN** agent kết thúc loop, phát tokens của response và event `done`

### Requirement: MCP tool loading khi khởi động
chatbot-agent SHALL dùng `langchain-mcp-adapters` (MultiServerMCPClient) để load tools từ dms-mcp Streamable-HTTP server một lần khi startup. Tools SHALL được cache ở module level và bind vào LLM cho mỗi request.

#### Scenario: Load tools thành công khi startup
- **WHEN** chatbot-agent khởi động và dms-mcp server đang chạy tại MCP_SERVER_URL
- **THEN** tools được load và sẵn sàng trong vòng 10 giây, log ghi số lượng tools đã load

#### Scenario: dms-mcp không khả dụng khi startup
- **WHEN** chatbot-agent khởi động nhưng dms-mcp server không phản hồi
- **THEN** chatbot-agent log warning, khởi động với empty tool list, health endpoint trả về degraded

### Requirement: Stateless — không lưu dữ liệu
chatbot-agent SHALL không lưu bất kỳ dữ liệu nào vào database, file, hay memory across requests. Mỗi request hoàn toàn độc lập dựa trên dữ liệu được truyền vào.

#### Scenario: Request độc lập không chia sẻ state
- **WHEN** hai request đồng thời được gửi đến chatbot-agent
- **THEN** mỗi request xử lý độc lập, không ảnh hưởng lẫn nhau, không có shared mutable state

### Requirement: Health check endpoint
chatbot-agent SHALL cung cấp endpoint `GET /health` trả về trạng thái của service và khả năng kết nối MCP.

#### Scenario: Health check khi tất cả dependencies khả dụng
- **WHEN** GET /health được gọi và dms-mcp đang chạy, LLM config mặc định hợp lệ
- **THEN** trả về HTTP 200 `{"status": "healthy", "mcp_tools_loaded": <count>}`

#### Scenario: Health check khi MCP không khả dụng
- **WHEN** GET /health được gọi và dms-mcp không phản hồi
- **THEN** trả về HTTP 200 `{"status": "degraded", "mcp_tools_loaded": 0, "reason": "MCP server unreachable"}`
