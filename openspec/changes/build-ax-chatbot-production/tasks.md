## 1. Chuẩn bị repository và infrastructure

- [ ] 1.1 Tạo cấu trúc thư mục `src/chatbot-agent/` (main.py, config.py, requirements.txt, agent/, api/)
- [ ] 1.2 Tạo cấu trúc solution `src/chatbot-man/` với 4 projects: AXChatbot.Domain, AXChatbot.Application, AXChatbot.Infrastructure, AXChatbot.Web
- [ ] 1.3 Tạo file `.env.example` với tất cả biến môi trường cần thiết (POSTGRES_PASSWORD, JWT_SECRET, LLM_API_KEY, MCP_SERVER_URL, AGENT_URL...)
- [ ] 1.4 Cập nhật `docker-compose.yml` thêm services: chatbot-postgres, chatbot-man, chatbot-agent với health checks và network isolation

## 2. chatbot-agent — Agent Core (Python)

- [ ] 2.1 Tạo `src/chatbot-agent/config.py` — đọc env vars: LLM_BASE_URL, LLM_MODEL, LLM_API_KEY, MCP_SERVER_URL, AGENT_MAX_ITERATIONS, HOST, PORT
- [ ] 2.2 Tạo `src/chatbot-agent/agent/state.py` — định nghĩa `AgentState` TypedDict với messages (Annotated với add_messages), session_id, iteration
- [ ] 2.3 Tạo `src/chatbot-agent/agent/tools.py` — `load_mcp_tools()` dùng MultiServerMCPClient kết nối dms-mcp Streamable-HTTP, cache module-level
- [ ] 2.4 Tạo `src/chatbot-agent/agent/graph.py` — LangGraph ReAct graph: nodes `call_llm` và `call_tools`, conditional routing, max_iterations guard
- [ ] 2.5 Tạo `src/chatbot-agent/api/chat.py` — POST /chat endpoint nhận `{messages, llm_config, max_iterations}`, trả về SSE stream (token, tool_call, tool_result, done, error events)
- [ ] 2.6 Tạo `src/chatbot-agent/api/health.py` — GET /health endpoint kiểm tra MCP tools loaded và LLM config validity
- [ ] 2.7 Tạo `src/chatbot-agent/main.py` — FastAPI app, lifespan hook để load MCP tools khi startup, mount routers
- [ ] 2.8 Tạo `src/chatbot-agent/requirements.txt` với pinned versions: fastapi, uvicorn, langgraph, langchain-openai, langchain-mcp-adapters
- [ ] 2.9 Tạo `src/chatbot-agent/Dockerfile` (Python 3.11 slim, non-root user)
- [ ] 2.10 Test chatbot-agent độc lập: curl POST /chat với dms-mcp đang chạy, kiểm tra SSE events output

## 3. chatbot-man — Domain Layer (AXChatbot.Domain)

- [ ] 3.1 Tạo `Entities/`: User, Session, Message, LLMConfig, RefreshToken, AuditLog với properties theo thiết kế DB (proposal.md section 7.1)
- [ ] 3.2 Tạo `Enums/`: MessageRole (User, Assistant, Tool), SessionStatus (Active, Archived), UserRole (Admin, User)
- [ ] 3.3 Tạo `Interfaces/`: ISessionRepository, IMessageRepository, IUserRepository, ILLMConfigRepository, IAuditLogRepository, IRefreshTokenRepository
- [ ] 3.4 Tạo `ValueObjects/`: SessionId, UserId (strongly-typed IDs nếu cần)

## 4. chatbot-man — Infrastructure Layer (AXChatbot.Infrastructure)

- [ ] 4.1 Tạo `Persistence/ChatbotDbContext.cs` — EF Core DbContext với DbSets cho tất cả entities, Npgsql provider
- [ ] 4.2 Tạo EF Core configurations cho mỗi entity (Fluent API): indexes, JSONB columns (tool_calls), relationships
- [ ] 4.3 Implement Repository classes: SessionRepository, MessageRepository, UserRepository, LLMConfigRepository, AuditLogRepository
- [ ] 4.4 Tạo `ExternalServices/AgentHttpClient.cs` — implement IAgentClient: POST /chat, forward SSE stream, handle HTTP errors
- [ ] 4.5 Tạo `Configuration/` — setup Npgsql, Serilog, Health Checks (DB + chatbot-agent), HttpClient factory
- [ ] 4.6 Tạo Initial EF Core migration: `dotnet ef migrations add InitialCreate`
- [ ] 4.7 Implement API key encryption/decryption service cho LLMConfig (sử dụng ASP.NET Core Data Protection hoặc AES-256)

## 5. chatbot-man — Application Layer (AXChatbot.Application)

- [ ] 5.1 Tạo DTOs: SessionDto, MessageDto, UserDto, LLMConfigDto, CreateSessionRequest, SendMessageRequest, LoginRequest, RefreshTokenRequest
- [ ] 5.2 Implement `SessionService`: CreateAsync, GetByIdAsync, GetByUserIdAsync, RenameAsync, DeleteAsync, AutoTitleAsync
- [ ] 5.3 Implement `MessageService`: SaveUserMessageAsync, SaveAssistantMessageAsync (gọi sau khi stream xong)
- [ ] 5.4 Implement `AuthService`: LoginAsync (verify password, issue JWT + refresh token), RefreshAsync, LogoutAsync (revoke token)
- [ ] 5.5 Implement `LLMConfigService`: CRUD, SetDefaultAsync, TestConnectionAsync (gọi thử LLM API)
- [ ] 5.6 Implement `ChatService`: gọi IAgentClient.StreamAsync với lịch sử messages + llm_config, coordinate với SessionService và MessageService
- [ ] 5.7 Implement `AuditService`: LogAsync — ghi audit log cho các hành động quan trọng
- [ ] 5.8 Cấu hình FluentValidation cho tất cả request DTOs

## 6. chatbot-man — Auth và JWT

- [ ] 6.1 Cài đặt ASP.NET Core Identity với custom User entity (extend IdentityUser), PostgreSQL store
- [ ] 6.2 Cấu hình JWT Bearer authentication: JwtSecurityTokenHandler, validate issuer/audience/signing key, 15-minute expiry
- [ ] 6.3 Tạo `AuthController`: POST /auth/login, POST /auth/refresh, POST /auth/logout
- [ ] 6.4 Implement refresh token rotation: generate, store, revoke-all khi user deactivated
- [ ] 6.5 Cấu hình account lockout: 5 lần thất bại → lockout 15 phút (ASP.NET Core Identity built-in)
- [ ] 6.6 Tạo authorization policies: "AdminOnly" (role=Admin), "AuthenticatedUser"

## 7. chatbot-man — Web Layer (AXChatbot.Web)

- [ ] 7.1 Tạo `Controllers/SessionController.cs` — CRUD API endpoints: GET/POST/PATCH/DELETE /api/sessions, GET /api/sessions/{id}
- [ ] 7.2 Tạo `Controllers/ChatController.cs` — POST /api/sessions/{id}/chat với SSE forwarding từ chatbot-agent đến browser
- [ ] 7.3 Tạo `Controllers/LLMConfigController.cs` — CRUD + /api/llm-configs/{id}/set-default + /api/llm-configs/{id}/test
- [ ] 7.4 Tạo `Controllers/Admin/UserController.cs` — admin user management API
- [ ] 7.5 Tạo `Controllers/Admin/SessionController.cs` — admin session oversight API
- [ ] 7.6 Tạo `Controllers/Admin/AuditLogController.cs` — admin audit log API
- [ ] 7.7 Tạo `/health` endpoint với ASP.NET Core Health Checks (DB + agent + mcp)
- [ ] 7.8 Cấu hình Program.cs: DI registration, middleware pipeline, EF migration on startup, Serilog, CORS

## 8. chatbot-man — Chat UI (Razor Views + JS)

- [ ] 8.1 Tạo `Views/Chat/Index.cshtml` — layout hai cột (sidebar + main), Razor partial views
- [ ] 8.2 Tạo `wwwroot/js/chat.js` — session list loading, new session, switch session, delete session (double-click rename)
- [ ] 8.3 Implement SSE client trong chat.js: kết nối đến /api/sessions/{id}/chat, handle token/tool_call/tool_result/done/error events
- [ ] 8.4 Implement message rendering: phân biệt role (user bên phải, assistant bên trái), streaming token append
- [ ] 8.5 Implement tool call collapsible UI: hiển thị `▸ [tool] <name>` khi nhận tool_call event, expand/collapse on click
- [ ] 8.6 Implement settings panel: dropdown chọn LLM config, save gọi PATCH /api/sessions/{id}
- [ ] 8.7 Tạo `Views/Auth/Login.cshtml` — login form, xử lý JWT storage (httpOnly cookie hoặc localStorage)
- [ ] 8.8 Implement auto-title: sau tin nhắn đầu tiên, gọi PATCH /api/sessions/{id} với title tự sinh

## 9. chatbot-man — Admin Panel (Razor Views)

- [ ] 9.1 Tạo `Views/Admin/Users/Index.cshtml` — bảng users với pagination, filter, deactivate/reset password actions
- [ ] 9.2 Tạo `Views/Admin/Sessions/Index.cshtml` — bảng sessions tất cả users, filter theo user/status/date
- [ ] 9.3 Tạo `Views/Admin/LLMConfigs/Index.cshtml` — CRUD LLM configs, test connection button, set default, api_key masked display
- [ ] 9.4 Tạo `Views/Admin/Health/Index.cshtml` — health dashboard với auto-refresh mỗi 30 giây, color indicators
- [ ] 9.5 Tạo `Views/Admin/AuditLogs/Index.cshtml` — audit log viewer với pagination và filter

## 10. Docker Compose và deployment

- [ ] 10.1 Cập nhật `docker-compose.yml`: thêm chatbot-postgres service (PostgreSQL 16), chatbot-man service, chatbot-agent service với depends_on và healthcheck
- [ ] 10.2 Cấu hình network: tạo `chatbot-network` Docker bridge network; chatbot-postgres và chatbot-agent KHÔNG bind port ra host (chỉ internal)
- [ ] 10.3 Tạo `src/chatbot-man/Dockerfile` (.NET 9 multi-stage build, non-root user, publish aot nếu có thể)
- [ ] 10.4 Tạo file `.env.example` với tất cả biến: POSTGRES_PASSWORD, POSTGRES_DB, JWT_SECRET, JWT_ISSUER, JWT_AUDIENCE, LLM_BASE_URL, LLM_MODEL, LLM_API_KEY, MCP_SERVER_URL, AGENT_URL
- [ ] 10.5 Test `docker compose up -d --build` — xác nhận tất cả services healthy, migration chạy tự động
- [ ] 10.6 Cập nhật `README.md` với hướng dẫn setup và chạy production stack

## 11. Integration tests và smoke tests

- [ ] 11.1 Viết integration test: tạo session → gửi tin nhắn → kiểm tra messages được lưu vào PostgreSQL
- [ ] 11.2 Viết smoke test cho chatbot-agent: POST /chat với mock LLM config → kiểm tra SSE events format
- [ ] 11.3 Viết smoke test cho auth flow: login → nhận JWT → dùng JWT gọi API → refresh token
- [ ] 11.4 Test end-to-end flow: browser → chatbot-man → chatbot-agent → dms-mcp → dms-engine (với dms-engine đang chạy)
