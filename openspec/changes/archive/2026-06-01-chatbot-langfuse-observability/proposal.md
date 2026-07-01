## Why

Hệ thống chatbot (`simple-chatbot-python`) hiện không có bất kỳ cơ chế quan sát (observability) nào — không có trace vết cuộc hội thoại, không đo lường latency, token usage, hay tốc độ sinh token. Người quản trị hệ thống không thể debug khi có lỗi, không thể đánh giá chất lượng LLM, và không có dữ liệu để tối ưu hóa chi phí vận hành. Langfuse là nền tảng observability mã nguồn mở chuyên biệt cho LLM application, tích hợp native với LangGraph qua callback, giải quyết toàn bộ các vấn đề trên.

## What Changes

- **Tích hợp Langfuse SDK** vào chatbot: mọi invocation của LangGraph graph đều được tự động trace thông qua `CallbackHandler` của Langfuse.
- **Trace toàn bộ workflow agent**: mỗi cuộc hội thoại tạo ra một `trace` trong Langfuse, ghi lại chuỗi node `call_llm` → `call_tools` → `call_llm` với đầy đủ input/output.
- **Đo lường LLM metrics tự động**: prompt tokens, completion tokens, total tokens, TTFT (time-to-first-token), latency end-to-end, token throughput (tokens/s) — thu thập qua streaming callback.
- **Capture tool call details**: mỗi lần agent gọi MCP tool đều được ghi lại như một `span` con trong trace với input args và output result.
- **Session và user context**: mỗi trace được gắn `session_id` và `user_id` để phân tách trace theo phiên hội thoại.
- **Cấu hình qua biến môi trường**: Langfuse host, public key, secret key đều cấu hình qua env vars — không hardcode.
- **Graceful degradation**: nếu Langfuse không khả dụng (không cấu hình hoặc offline), chatbot tiếp tục hoạt động bình thường mà không có lỗi.

## Capabilities

### New Capabilities

- `langfuse-tracing`: Tích hợp Langfuse `CallbackHandler` vào LangGraph graph để tự động trace toàn bộ workflow agent — bao gồm LLM calls, tool calls, và session context. Cung cấp dashboard real-time cho metrics: token usage, latency, TTFT, token throughput.

### Modified Capabilities

*(Không có capability hiện tại nào thay đổi yêu cầu — chỉ thêm instrumentation layer.)*

## Impact

- **`src/experiment/simple-chatbot-python/agent/graph.py`**: Inject `CallbackHandler` vào `graph.astream_events()` call; thêm logic đo TTFT từ streaming events.
- **`src/experiment/simple-chatbot-python/config.py`**: Thêm các biến môi trường Langfuse (`LANGFUSE_HOST`, `LANGFUSE_PUBLIC_KEY`, `LANGFUSE_SECRET_KEY`, `LANGFUSE_ENABLED`).
- **`src/experiment/simple-chatbot-python/requirements.txt`**: Thêm dependency `langfuse>=2.0.0`.
- **`src/experiment/simple-chatbot-python/Dockerfile`**: Không thay đổi (dependency được cài qua requirements.txt).
- **Docker Compose / `.env`**: Người vận hành cần cấu hình Langfuse credentials.
- **Không có breaking changes**: API endpoints, SSE event format, database schema giữ nguyên.
