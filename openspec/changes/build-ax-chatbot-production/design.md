## Context

Dự án `sample-agent` hiện có:
- **`src/experiment/simple-chatbot-python/`** — chatbot thử nghiệm, xác nhận tính khả thi của LangGraph + MCP nhưng dùng SQLite, không có auth, thiếu quản trị.
- **`src/dms-mcp/`** — MCP server sẵn sàng, chạy Streamable-HTTP transport (:8011).
- **`src/dms-engine/`** — DMS Engine ASP.NET Core chạy (:8080).
- **`src/ocr-service/`** — OCR service Python (:8000).

Kiến trúc production `AX Chatbot` tách thành hai thành phần chính giao tiếp qua HTTP/SSE nội bộ:
- **`chatbot-man`** (ASP.NET Core 9 MVC) — lớp quản lý, UI, auth, persistence.
- **`chatbot-agent`** (Python FastAPI + LangGraph) — lõi AI agent, stateless.

## Goals / Non-Goals

**Goals:**
- Xây dựng `chatbot-man` với Onion Architecture (Domain / Application / Infrastructure / Web)
- Xây dựng `chatbot-agent` stateless FastAPI + LangGraph, SSE streaming
- Xác thực người dùng qua ASP.NET Core Identity + JWT
- PostgreSQL cho toàn bộ persistence (sessions, messages, users, llm_configs, audit_logs)
- Admin panel quản lý users, sessions, LLM configurations
- Docker Compose deployment cho toàn bộ production stack
- Health checks và structured logging (Serilog + OpenTelemetry)

**Non-Goals:**
- Không tích hợp thêm MCP servers mới ngoài dms-mcp (ocr-mcp là tùy chọn giai đoạn sau)
- Không xây dựng mobile app client
- Không triển khai Kubernetes / managed cloud — chỉ Docker Compose
- Không thay đổi `dms-mcp`, `dms-engine`, `ocr-service`
- Không xây dựng multi-tenant billing system

## Decisions

### D1 — Tách chatbot-man (.NET) và chatbot-agent (Python)

**Quyết định:** Hai service riêng biệt, giao tiếp qua HTTP REST + SSE nội bộ.

**Lý do:** Python ecosystem (LangGraph, langchain-mcp-adapters) là best-in-class cho AI agent. .NET ecosystem tốt hơn cho RBAC, EF Core migrations, Razor UI, Identity. Giữ riêng giúp mỗi phần phát triển và test độc lập.

**Thay thế đã xem xét:**
- All-Python (FastAPI toàn bộ): bỏ qua sức mạnh ASP.NET Core Identity, EF Core, Razor Views cho quản trị.
- All-.NET (Semantic Kernel): mất LangGraph graph visibility và langchain-mcp-adapters tooling.

### D2 — chatbot-agent hoàn toàn stateless

**Quyết định:** chatbot-agent không lưu bất kỳ state nào. Toàn bộ lịch sử hội thoại được truyền từ chatbot-man theo mỗi request.

**Lý do:** Đơn giản hóa horizontal scaling, không cần session affinity, dễ restart không mất context. chatbot-man là single source of truth.

**Thay thế đã xem xét:** LangGraph checkpoints trong agent — thêm phức tạp, checkpoint storage phải sync với chatbot-man DB.

### D3 — PostgreSQL duy nhất cho chatbot_db

**Quyết định:** Dùng một PostgreSQL instance chứa cả `chatbot_db` (chatbot-man) và có thể share với `dms_db` nếu cùng infrastructure.

**Lý do:** SQLite không phù hợp concurrent writes multi-user. PostgreSQL có JSONB cho tool_calls, full-text search, row-level security.

**Thay thế đã xem xét:** SQL Server — chi phí license không cần thiết; MongoDB — overkill cho relational session/message model.

### D4 — SSE streaming end-to-end

**Quyết định:** chatbot-agent → chatbot-man → browser đều dùng SSE (`text/event-stream`).

**Lý do:** Nhất quán với experiment đã kiểm chứng. SSE đơn giản hơn WebSocket cho one-way streaming, hoạt động tốt qua HTTP/1.1 và HTTP/2.

**Thay thế đã xem xét:** WebSocket — bidirectional không cần thiết, phức tạp hơn khi proxy qua IIS/Nginx.

### D5 — Onion Architecture cho chatbot-man

**Quyết định:** 4 project: `AXChatbot.Domain`, `AXChatbot.Application`, `AXChatbot.Infrastructure`, `AXChatbot.Web`.

**Lý do:** Domain không phụ thuộc infrastructure. Application services dễ unit test. Repository pattern cho phép swap DB nếu cần.

**Thay thế đã xem xét:** Layered MVC đơn giản — không đủ tách biệt cho long-term maintainability.

### D6 — MCP Tool Loading một lần khi khởi động chatbot-agent

**Quyết định:** `langchain-mcp-adapters` load tools từ dms-mcp một lần khi startup, cache trong module-level.

**Lý do:** Tránh overhead per-request, dms-mcp tool list ít thay đổi. Nếu tools thay đổi, restart chatbot-agent là acceptable.

**Thay thế đã xem xét:** Lazy load per-request — overhead MCP handshake không cần thiết.

### D7 — JWT Auth với Refresh Token

**Quyết định:** ASP.NET Core Identity phát JWT access token (15 phút) + refresh token (7 ngày) lưu trong PostgreSQL.

**Lý do:** Stateless JWT cho API clients. Refresh token cho UX liền mạch. ASP.NET Core Identity quản lý password hash, lockout, role claims.

**Thay thế đã xem xét:** Cookie auth only — không phù hợp cho API clients (mobile, external).

## Risks / Trade-offs

- **[Risk] chatbot-agent dependency trên LangGraph/langchain-mcp-adapters API thay đổi nhanh** → Ghim version cụ thể trong `requirements.txt`, có test smoke cho tool loading.

- **[Risk] SSE forwarding qua chatbot-man → browser có thể bị proxy timeout** → Cấu hình `proxy_read_timeout 300s` trong Nginx; `Request.HttpContext.Response.Headers["X-Accel-Buffering"] = "no"` trong .NET controller.

- **[Risk] LLM không hỗ trợ tool calling (model selection sai)** → chatbot-agent validate tool calling support khi khởi động; trả error event SSE rõ ràng nếu LLM không generate tool calls.

- **[Risk] PostgreSQL connection pool exhausted dưới load cao** → Cấu hình `MaxPoolSize` trong Npgsql connection string; monitor với Health Check `/health/db`.

- **[Trade-off] Two-service architecture tăng latency nội bộ ~10-50ms** → Chấp nhận được; bù lại bằng developer experience và maintainability tốt hơn.

- **[Trade-off] Hai ngôn ngữ trong cùng repo** → Team cần biết cả .NET và Python; Docker Compose giảm friction khi chạy local.

## Migration Plan

1. **Giai đoạn 1**: Xây dựng `chatbot-agent` trước — ít phụ thuộc, có thể test độc lập với curl/Postman ngay.
2. **Giai đoạn 2**: Xây dựng `chatbot-man` — Domain → Application → Infrastructure → Web theo thứ tự Onion.
3. **Giai đoạn 3**: Integration — kết nối chatbot-man gọi chatbot-agent, test end-to-end SSE flow.
4. **Giai đoạn 4**: Docker Compose — thêm chatbot-man, chatbot-agent, PostgreSQL vào `docker-compose.yml`.
5. **Rollback**: `simple-chatbot-python` vẫn giữ nguyên, có thể switch về bằng cách thay URL trong MCP config. Không có DB migration destructive vì dùng DB mới (`chatbot_db`).

## Open Questions

- **Q1**: chatbot-agent có cần kết nối `ocr-mcp` ngay từ đầu hay chỉ `dms-mcp`? → Đề xuất: chỉ `dms-mcp` trong giai đoạn 1.
- **Q2**: Admin panel cần Razor Pages hay đủ dùng API + SPA nhỏ? → Đề xuất: Razor Pages/MVC Views để nhất quán với ASP.NET Core tooling.
- **Q3**: Có cần multi-tenant (nhiều organization) ngay không? → Không, single-tenant trước; thiết kế DB để có thể thêm `tenant_id` sau.
- **Q4**: LLM config có phải per-user hay system-wide? → Đề xuất: có `system default` + cho phép user override nếu có quyền.
