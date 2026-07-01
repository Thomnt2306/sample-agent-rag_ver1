## 1. Cài đặt Dependencies

- [x] 1.1 Thêm `langfuse>=4.0.0` vào `src/experiment/simple-chatbot-python/requirements.txt` (upgraded to v4.6.1 — OTel-based, compatible with LangChain v1.x)
- [x] 1.2 Cài đặt dependency vào virtual environment và xác nhận import thành công

## 2. Cấu hình Langfuse

- [x] 2.1 Thêm các biến môi trường Langfuse vào `config.py`: `LANGFUSE_ENABLED`, `LANGFUSE_HOST`, `LANGFUSE_PUBLIC_KEY`, `LANGFUSE_SECRET_KEY`
- [x] 2.2 Implement hàm `get_langfuse_handler(session_id: str) -> CallbackHandler | None` trong `config.py` — trả về `None` khi disabled hoặc keys trống
- [x] 2.3 Thêm `.env.example` (hoặc cập nhật nếu đã có) với các biến Langfuse và giá trị mẫu

## 3. Tích hợp Callback vào Agent Graph

- [x] 3.1 Cập nhật `stream_agent_events()` trong `agent/graph.py` để gọi `get_langfuse_handler(session_id)` trước khi invoke graph
- [x] 3.2 Inject `CallbackHandler` vào `graph.astream_events()` qua `config={"callbacks": [handler]}` khi handler khác `None`
- [x] 3.3 Implement TTFT measurement: ghi `time.monotonic()` trước graph call, ghi timestamp khi nhận `on_chat_model_stream` event đầu tiên
- [x] 3.4 Sau khi graph hoàn thành, ghi TTFT (ms) lên Langfuse trace qua `Langfuse().create_score(trace_id=handler.last_trace_id, ...)` (v4 API)
- [x] 3.5 Đảm bảo handler flush async sau khi stream kết thúc (`handler.flush()` nếu cần)

## 4. Docker Compose — Langfuse Self-Hosted

- [x] 4.1 Thêm service `langfuse-db` (PostgreSQL 15) vào `docker-compose.yml` với profile `observability` và healthcheck
- [x] 4.2 Thêm service `langfuse` vào `docker-compose.yml` với profile `observability`, depends on `langfuse-db` healthy
- [x] 4.3 Cấu hình Langfuse service với các env vars mặc định (NEXTAUTH_SECRET, ENCRYPTION_KEY, default credentials)
- [x] 4.4 Xác nhận `docker compose --profile observability up` khởi động thành công và Langfuse UI accessible tại `http://localhost:3000`

## 5. Kiểm thử

- [x] 5.1 Viết unit test `tests/unit/test_chatbot_langfuse.py` kiểm tra `get_langfuse_handler()` trả về `None` khi `LANGFUSE_ENABLED=false`
- [x] 5.2 Viết unit test kiểm tra `stream_agent_events()` không raise exception khi handler là `None` (graceful degradation)
- [x] 5.3 Integration test thủ công: gửi message qua chatbot, xác nhận trace xuất hiện trong Langfuse UI với đầy đủ session_id, token counts, và tool call spans

## 6. Cập nhật Documentation

- [x] 6.1 Cập nhật `src/experiment/simple-chatbot-python/README.md` với phần "Observability với Langfuse": hướng dẫn cấu hình env vars, khởi động Docker profile, và truy cập dashboard
- [x] 6.2 Cập nhật `docker-compose.yml` comments giải thích profile `observability`
