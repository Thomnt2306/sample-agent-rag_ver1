## Context

Hệ thống `simple-chatbot-python` là một FastAPI application với LangGraph ReAct agent, hỗ trợ streaming SSE và tích hợp MCP tools. Hiện tại agent chạy hoàn toàn "black-box" — không có log chi tiết về LLM calls, không đo latency, không có dashboard theo dõi. Khi xảy ra lỗi (timeout, tool failure, hallucination), người vận hành phải đọc raw log và tái hiện thủ công.

Langfuse là open-source LLM observability platform (self-hostable), cung cấp SDK Python với `CallbackHandler` tích hợp native với LangChain/LangGraph. Khi inject callback vào graph, toàn bộ trace (nodes, LLM spans, tool spans) được ghi lại tự động mà không cần sửa logic nghiệp vụ.

**Constraints:**
- Không được thay đổi SSE event format (frontend phụ thuộc vào định dạng hiện tại).
- Không được làm chậm streaming UX — Langfuse flush phải async/non-blocking.
- Hệ thống phải tiếp tục hoạt động khi Langfuse offline (graceful degradation).

## Goals / Non-Goals

**Goals:**
- Mỗi invocation của graph (một lượt hỏi-đáp) tạo ra một `trace` trong Langfuse.
- Mỗi trace ghi đầy đủ: session ID, user message, model config, token counts, TTFT, total latency.
- Tool calls được ghi như span con bên trong trace (input args + output result).
- Cấu hình Langfuse qua env vars; có thể disable hoàn toàn bằng `LANGFUSE_ENABLED=false`.
- Langfuse self-hosted Docker được thêm vào `docker-compose.yml` cho môi trường dev.

**Non-Goals:**
- Không xây dựng custom dashboard — dùng Langfuse UI built-in.
- Không implement evaluation pipeline (dataset, scoring) — đó là Phase 3.
- Không trace DMS Engine hay OCR Service — chỉ trace chatbot agent.
- Không thêm authentication cho Langfuse UI (môi trường lab nội bộ).

## Decisions

### D1: Dùng `langfuse.callback.CallbackHandler` thay vì manual spans

**Quyết định**: Inject `CallbackHandler` vào `graph.astream_events()` qua tham số `config={"callbacks": [handler]}`.

**Lý do**: LangGraph gọi tất cả LangChain callbacks tự động cho mọi node — không cần sửa từng node. Thay thế (manual `langfuse.trace()` + `span()`) yêu cầu wrap từng node, dễ bỏ sót và tăng coupling.

**Alternatives considered**: OpenTelemetry (quá phức tạp cho chatbot lab); LangSmith (SaaS, không self-hostable miễn phí).

---

### D2: Tạo `CallbackHandler` per-request, không singleton

**Quyết định**: Mỗi lần `stream_agent_events()` được gọi, tạo một `CallbackHandler` mới với `trace_id` = `session_id + timestamp`.

**Lý do**: Langfuse handler giữ state của một trace. Nếu dùng singleton, các concurrent requests sẽ lẫn lộn trace. Overhead tạo handler mới là không đáng kể.

---

### D3: Đo TTFT (Time-to-First-Token) trong `stream_agent_events()`

**Quyết định**: Ghi `time.monotonic()` trước khi gọi `graph.astream_events()`, và ghi timestamp khi nhận được `on_chat_model_stream` event đầu tiên. Gửi TTFT metric lên Langfuse qua `handler.trace.score()` hoặc qua custom metadata.

**Lý do**: LangGraph streaming callback không expose TTFT natively — phải tự đo. `time.monotonic()` là đơn vị chính xác nhất cho đo lường sub-second trên Python.

---

### D4: Langfuse Docker trong `docker-compose.yml` (môi trường dev)

**Quyết định**: Thêm service `langfuse` (và PostgreSQL dependency) vào `docker-compose.yml` với profile `observability` để không bắt buộc chạy khi không cần.

**Lý do**: Langfuse yêu cầu PostgreSQL. Dùng Docker Compose profile tránh việc làm nặng setup mặc định cho người mới. Thay thế (Langfuse Cloud) yêu cầu internet và có chi phí.

---

### D5: Graceful degradation — disable khi `LANGFUSE_ENABLED=false` hoặc keys trống

**Quyết định**: Trong `config.py`, thêm hàm `get_langfuse_handler()` trả về `None` nếu disabled. Trong `stream_agent_events()`, nếu handler là `None`, bỏ qua callbacks config — không raise exception.

**Lý do**: Môi trường development thường không có Langfuse. Fail-fast ở đây làm gián đoạn toàn bộ chatbot, không chấp nhận được.

## Risks / Trade-offs

| Risk | Mitigation |
|------|------------|
| Langfuse flush làm tăng latency cuối request | Dùng `flush_at` và `flush_interval` config; callback flush là async không block stream |
| Token counts không chính xác với streaming | Langfuse `CallbackHandler` tự aggregate từng chunk — kiểm tra với non-streaming model để validate |
| Docker Compose profile `observability` bị quên | Ghi rõ trong README và `.env.example` |
| Langfuse PostgreSQL init chậm | Thêm `healthcheck` và `depends_on.condition: service_healthy` |
| Sensitive data trong trace (user messages) | Langfuse self-hosted — data không rời khỏi hạ tầng nội bộ |

## Migration Plan

1. Thêm Langfuse vào `requirements.txt` (không breaking).
2. Thêm env vars vào `config.py` với default `LANGFUSE_ENABLED=false` — không ảnh hưởng môi trường hiện tại.
3. Cập nhật `stream_agent_events()` để inject callback khi enabled.
4. Thêm Langfuse + PostgreSQL services vào `docker-compose.yml` với profile `observability`.
5. Viết unit test kiểm tra graceful degradation khi handler là `None`.
6. Cập nhật `README.md` với hướng dẫn bật Langfuse.

**Rollback**: Xóa env var `LANGFUSE_ENABLED=true` (hoặc set `=false`) — chatbot trở về trạng thái không trace ngay lập tức, không cần redeploy.

## Open Questions

- Langfuse version: v2.x (stable) hay v3.x (mới, breaking changes trong SDK)? → Dùng `langfuse>=2.0.0,<3.0.0` để tránh surprise.
- TTFT có cần expose qua SSE event mới để frontend hiển thị không? → Ngoài scope của change này.
