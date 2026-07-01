# AX Chatbot — Tài liệu Kiến trúc Hệ thống

**Tổ chức:** Cyber Eye — Beyond Your Eyes  
**Phiên bản tài liệu:** 1.0  
**Ngày:** Tháng 6, 2026  
**Loại tài liệu:** Architecture Decision Record (ADR) — Mức cao  
**Phạm vi:** Kiến trúc production cho nền tảng AX Chatbot

---

## 1. Tổng quan

**AX Chatbot** là nền tảng Chatbot thông minh được xây dựng bởi **Cyber Eye**, cho phép người dùng tương tác với các hệ thống nghiệp vụ (DMS, OCR, và các dịch vụ tương lai) thông qua ngôn ngữ tự nhiên. Nền tảng kế thừa và nâng cấp toàn diện từ bản thử nghiệm `simple-chatbot-python`, tách bạch rõ ràng hai mối quan tâm cốt lõi:

- **Quản lý & Giao diện (chatbot-man):** Xây dựng trên ASP.NET Core 9 MVC theo Onion Architecture — chịu trách nhiệm UI, quản lý phiên, xác thực, cấu hình và vận hành hệ thống.
- **Lõi AI Agent (chatbot-agent):** Xây dựng bằng Python + LangGraph — chịu trách nhiệm suy luận, gọi công cụ MCP, streaming kết quả về client.

Hai thành phần giao tiếp qua REST + SSE nội bộ, đảm bảo mỗi phần có thể phát triển, kiểm thử và triển khai độc lập.

---

## 2. Bối cảnh & Động lực Refactor

Bản thử nghiệm (`simple-chatbot-python`) đã xác nhận tính khả thi của kiến trúc LangGraph + MCP nhưng bộc lộ các hạn chế khi đưa vào production:

| Hạn chế thử nghiệm | Hướng giải quyết trong AX Chatbot |
|---|---|
| SQLite — không phù hợp multi-user, concurrent write | PostgreSQL với connection pooling |
| Toàn bộ Python — khó quản lý RBAC, UI phức tạp | .NET Core 9 MVC cho management layer |
| Không có authn/authz | ASP.NET Core Identity + JWT |
| Thiếu observability | Serilog + OpenTelemetry + Health Checks |
| Không có admin UI | Razor Pages / MVC views quản lý sessions, cấu hình LLM |
| Deploy thủ công | Docker Compose + CI/CD ready |

---

## 3. Kiến trúc Tổng thể

### 3.1 Sơ đồ thành phần mức cao

```
┌─────────────────────────────────────────────────────────────────────┐
│                         CLIENT LAYER                                │
│   Browser  │  Mobile App  │  API Consumer (OpenAPI)                 │
└───────────────────────────┬─────────────────────────────────────────┘
                            │ HTTPS
┌───────────────────────────▼─────────────────────────────────────────┐
│              chatbot-man  (ASP.NET Core 9 MVC)  :8081               │
│                                                                     │
│  ┌───────────────┐  ┌──────────────────┐  ┌─────────────────────┐  │
│  │  Presentation │  │   Application    │  │  Infrastructure     │  │
│  │  MVC Views    │  │   Services       │  │  EF Core + Npgsql   │  │
│  │  Razor Pages  │  │   Session Mgmt   │  │  Repository impl    │  │
│  │  REST API     │  │   Auth / RBAC    │  │  Outbox publisher   │  │
│  │  Controllers  │  │   Config Mgmt    │  │  HttpClient factory │  │
│  └───────────────┘  └──────────────────┘  └─────────────────────┘  │
└──────────────────────────────┬──────────────────────────────────────┘
                               │ HTTP REST (internal)
                               │ SSE forwarding
┌──────────────────────────────▼──────────────────────────────────────┐
│              chatbot-agent  (FastAPI + LangGraph)  :8082            │
│                                                                     │
│  ┌────────────────┐  ┌─────────────────┐  ┌──────────────────────┐ │
│  │  FastAPI       │  │  Agent Core     │  │  MCP Client Layer    │ │
│  │  Chat endpoint │  │  LangGraph      │  │  langchain-mcp-      │ │
│  │  SSE streaming │  │  ReAct Graph    │  │  adapters            │ │
│  │  Health API    │  │  State mgmt     │  │  Tool registry       │ │
│  └────────────────┘  └─────────────────┘  └──────────────────────┘ │
└──────────────────────────────┬──────────────────────────────────────┘
                               │ MCP Streamable-HTTP
      ┌────────────────────────┴────────────────────────┐
      ▼                                                  ▼
┌─────────────┐                                  ┌─────────────┐
│  dms-mcp    │                                  │  ocr-mcp    │
│  :8011      │                                  │  :8012      │
└──────┬──────┘                                  └──────┬──────┘
       │ HTTP REST                                      │ HTTP REST
       ▼                                                ▼
┌─────────────┐                                  ┌─────────────┐
│ DMS Engine  │                                  │ OCR Service │
│ ASP.NET Core│                                  │ Python      │
│ :8080       │                                  │ :8000       │
└──────┬──────┘                                  └─────────────┘
       │
       ▼
┌─────────────────────────────────────────────────────────────────────┐
│                    DATA LAYER                                       │
│  PostgreSQL :5432                                                   │
│  ┌──────────────────────┐   ┌─────────────────────────────────────┐ │
│  │  chatbot_db          │   │  dms_db (DMS Engine riêng)          │ │
│  │  - sessions          │   │  - documents                        │ │
│  │  - messages          │   │  - documents_fts                    │ │
│  │  - users             │   └─────────────────────────────────────┘ │
│  │  - llm_configs       │                                           │
│  │  - audit_logs        │                                           │
│  └──────────────────────┘                                           │
└─────────────────────────────────────────────────────────────────────┘
```

### 3.2 Nguyên tắc kiến trúc

- **Separation of Concerns:** chatbot-man không chứa logic AI. chatbot-agent không chứa logic nghiệp vụ quản lý.
- **API-First:** Giao tiếp giữa các thành phần qua hợp đồng HTTP/REST rõ ràng, có OpenAPI spec.
- **Stateless Agent:** chatbot-agent không lưu trạng thái — toàn bộ lịch sử hội thoại được truyền từ chatbot-man xuống theo từng request.
- **Single Source of Truth:** PostgreSQL là nơi duy nhất lưu trữ trạng thái bền vững của hệ thống chatbot.

---

## 4. chatbot-man — Quản lý & Giao diện (.NET Core 9)

### 4.1 Onion Architecture (3 lớp)

```
src/chatbot-man/
├── AXChatbot.Domain/           ← Lớp 1: Domain
│   ├── Entities/               (Session, Message, User, LLMConfig...)
│   ├── Enums/                  (MessageRole, SessionStatus...)
│   ├── Interfaces/             (ISessionRepository, IMessageRepository...)
│   └── ValueObjects/           (SessionId, UserId...)
│
├── AXChatbot.Application/      ← Lớp 2: Application
│   ├── Services/               (SessionService, ChatService, AuthService...)
│   ├── DTOs/                   (Request/Response models)
│   ├── Interfaces/             (IAgentClient, ILLMConfigService...)
│   └── Validators/             (FluentValidation)
│
├── AXChatbot.Infrastructure/   ← Lớp 3: Infrastructure
│   ├── Persistence/            (EF Core DbContext, Migrations, Repositories)
│   ├── ExternalServices/       (AgentHttpClient — gọi chatbot-agent)
│   └── Configuration/          (PostgreSQL, Logging, Health checks)
│
└── AXChatbot.Web/              ← Entry Point
    ├── Controllers/            (API + MVC Controllers)
    ├── Views/                  (Razor Views cho Chat UI + Admin)
    └── wwwroot/                (JS, CSS assets)
```

### 4.2 Trách nhiệm chính

**Presentation Layer:**
- Chat UI (Razor Views + Vanilla JS/Alpine.js) với SSE streaming
- Admin panel: quản lý users, sessions, cấu hình LLM
- REST API controllers (cho mobile client hoặc external integration)

**Application Layer:**
- Quản lý vòng đời session: tạo, lấy, xóa, đổi tên
- Forwarding request đến chatbot-agent, nhận SSE, persist kết quả vào PostgreSQL
- Xác thực và phân quyền (ASP.NET Core Identity + JWT)
- Quản lý cấu hình LLM (base URL, model, temperature) theo từng user hoặc tenant

**Infrastructure Layer:**
- EF Core + Npgsql: Code First migrations, repository pattern
- `IAgentClient`: HttpClient factory gọi chatbot-agent, handle SSE forwarding
- Serilog: structured logging → console + file (production: có thể bổ sung Elasticsearch sink)
- Health checks: `/health` kiểm tra DB, chatbot-agent, MCP servers

### 4.3 Luồng xử lý một tin nhắn

```
1. User gửi POST /chat/{sessionId}  →  ChatController
2. ChatController  →  ChatService.SendMessageAsync(sessionId, userMessage)
3. ChatService tải lịch sử từ PostgreSQL
4. ChatService gọi IAgentClient.StreamAsync(history, userMessage, config)
5. AgentHttpClient POST đến chatbot-agent :8082/chat  (SSE)
6. ChatController forward SSE stream đến browser
7. Sau khi stream kết thúc, ChatService persist assistant message vào DB
```

---

## 5. chatbot-agent — Lõi AI Agent (Python + LangGraph)

### 5.1 Cấu trúc thư mục

```
src/chatbot-agent/
├── main.py                     # FastAPI app entry point
├── config.py                   # Env-based configuration
├── requirements.txt
│
├── agent/
│   ├── graph.py                # LangGraph ReAct graph definition
│   ├── state.py                # AgentState TypedDict
│   └── tools.py                # MCP tool registry, lazy loader
│
└── api/
    ├── chat.py                 # SSE streaming chat endpoint
    └── health.py               # Health check endpoint
```

### 5.2 Trách nhiệm chính

- Nhận request từ chatbot-man: `{ messages, llm_config, max_iterations }`
- Nạp MCP tools từ các server đã đăng ký (dms-mcp, ocr-mcp)
- Chạy LangGraph ReAct loop: `call_llm → call_tools → call_llm → ...`
- Stream từng event (token, tool_call, tool_result, done, error) qua SSE về chatbot-man
- **Không lưu trữ dữ liệu** — hoàn toàn stateless

### 5.3 API contract với chatbot-man

```
POST /chat
Content-Type: application/json

{
  "messages": [...],        // Lịch sử hội thoại đầy đủ (chatbot-man cung cấp)
  "llm_config": {
    "base_url": "...",
    "model": "...",
    "temperature": 0.3,
    "api_key": "..."
  },
  "mcp_servers": ["dms", "ocr"],
  "max_iterations": 10
}

→ Response: text/event-stream (SSE)
  data: {"type": "token", "content": "..."}
  data: {"type": "tool_call", "tool": "...", "args": {...}}
  data: {"type": "tool_result", "tool": "...", "result": {...}}
  data: {"type": "done"}
  data: {"type": "error", "message": "..."}
```

---

## 6. Mô hình Tương tác giữa các Thành phần

### 6.1 Sơ đồ sequence — Luồng chat cơ bản

```
Browser          chatbot-man         chatbot-agent        dms-mcp          LLM
   │                  │                    │                  │              │
   │─POST /chat──────►│                    │                  │              │
   │                  │─ Tải history ──────►│ (PostgreSQL)     │              │
   │                  │─ POST /chat ───────►│                  │              │
   │                  │                    │─ bind_tools() ───►│              │
   │                  │                    │◄─ tool schemas ───│              │
   │                  │                    │─ ainvoke(messages)──────────────►│
   │                  │                    │◄─ tool_calls ───────────────────│
   │                  │                    │─ invoke tool ────►│              │
   │                  │                    │◄─ result ─────────│              │
   │                  │                    │─ ainvoke(+result)───────────────►│
   │                  │                    │◄─ text tokens ──────────────────│
   │◄─ SSE: token ────│◄─ SSE: token ──────│                  │              │
   │◄─ SSE: done ─────│◄─ SSE: done ───────│                  │              │
   │                  │─ Persist msg ──►   │ (PostgreSQL)      │              │
```

### 6.2 Sơ đồ sequence — Quản lý cấu hình LLM (Admin)

```
Admin Browser     chatbot-man        PostgreSQL
      │                │                  │
      │─GET /admin/llm─►│                  │
      │                 │─ SELECT configs ─►│
      │◄─ Render page ──│◄─ configs ────────│
      │─POST /admin/llm─►│                  │
      │  {model, url}   │─ UPDATE config ──►│
      │◄─ 200 OK ────── │                  │
```

---

## 7. Thiết kế Dữ liệu (PostgreSQL)

### 7.1 Database chatbot_db — Các entity chính

```
users               sessions              messages
─────               ────────              ────────
id (uuid)           id (uuid)             id (uuid)
email               user_id → users       session_id → sessions
password_hash       title                 role (user|assistant|tool)
role (admin|user)   status                content (text)
created_at          llm_config_id         tool_calls (jsonb)
                    created_at            tool_name
                    updated_at            created_at

llm_configs         audit_logs
───────────         ──────────
id (uuid)           id (bigserial)
name                user_id
base_url            action
model               resource_id
temperature         details (jsonb)
is_default          created_at
created_by
```

> Chi tiết migration scripts và index strategy sẽ được định nghĩa ở phase thiết kế tiếp theo.

---

## 8. Triển khai với Docker

### 8.1 Cấu trúc Docker Compose

```yaml
# docker-compose.yml (tóm lược)
services:

  postgres:
    image: postgres:16-alpine
    environment:
      POSTGRES_DB: chatbot_db
      POSTGRES_USER: axchatbot
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    volumes:
      - pgdata:/var/lib/postgresql/data
    ports:
      - "5432:5432"

  chatbot-man:
    build: ./src/chatbot-man
    ports:
      - "8081:8080"
    environment:
      - ConnectionStrings__Default=Host=postgres;...
      - AgentService__BaseUrl=http://chatbot-agent:8082
    depends_on:
      - postgres

  chatbot-agent:
    build: ./src/chatbot-agent
    ports:
      - "8082:8082"
    environment:
      - MCP_DMS_URL=http://dms-mcp:8011/mcp
      - MCP_OCR_URL=http://ocr-mcp:8012/mcp
    depends_on:
      - dms-mcp
      - ocr-mcp

  dms-mcp:
    build: ./src/dms-mcp
    ports:
      - "8011:8011"
    environment:
      - DMS_ENGINE_URL=http://dms-engine:8080

  dms-engine:
    build: ./src/dms-engine
    ports:
      - "3000:8080"

  ocr-service:
    build: ./src/ocr-service
    ports:
      - "8000:8000"
```

### 8.2 Ports tổng hợp

| Service | Container port | Host port | Mô tả |
|---|---|---|---|
| chatbot-man | 8080 | **8081** | Management UI + REST API |
| chatbot-agent | 8082 | **8082** | Agent Core (FastAPI SSE) |
| dms-engine | 8080 | 3000 | DMS Engine (ASP.NET) |
| ocr-service | 8000 | 8000 | OCR Engine (Python) |
| dms-mcp | 8011 | 8011 | DMS MCP Server |
| PostgreSQL | 5432 | 5432 | Database chính |

---

## 9. Mô hình Triển khai Production

### 9.1 Ubuntu (Khuyến nghị cho server production)

**Môi trường:** Ubuntu 22.04 LTS / 24.04 LTS

**Yêu cầu hệ thống tối thiểu:**

| Tài nguyên | Tối thiểu | Khuyến nghị |
|---|---|---|
| CPU | 4 vCPU | 8 vCPU |
| RAM | 8 GB | 16 GB |
| Disk | 40 GB SSD | 100 GB SSD |
| OS | Ubuntu 22.04 LTS | Ubuntu 24.04 LTS |

**Stack triển khai:**

```
Nginx (reverse proxy, SSL termination)
  │
  ├── → :8081  chatbot-man   (Docker container)
  └── → :8082  chatbot-agent (Docker container)

Docker Engine 24+ + Docker Compose v2
PostgreSQL 16 (Docker hoặc managed service như RDS/Cloud SQL)
```

**Quy trình cài đặt cơ bản:**

```bash
# 1. Cài Docker
curl -fsSL https://get.docker.com | sh
sudo usermod -aG docker $USER

# 2. Cài Nginx
sudo apt install -y nginx certbot python3-certbot-nginx

# 3. Clone và khởi chạy
git clone <repo>
cp .env.example .env
# Điền POSTGRES_PASSWORD, JWT_SECRET, LLM_API_KEY...
docker compose up -d --build

# 4. Cấu hình Nginx virtual host
# Proxy /api/agent/ → localhost:8082
# Proxy /          → localhost:8081
# certbot --nginx -d chatbot.example.com
```

**Systemd service** cho auto-start:

```ini
[Unit]
Description=AX Chatbot
After=docker.service
Requires=docker.service

[Service]
WorkingDirectory=/opt/axchatbot
ExecStart=/usr/bin/docker compose up
ExecStop=/usr/bin/docker compose down
Restart=always

[Install]
WantedBy=multi-user.target
```

**Lưu ý vận hành trên Ubuntu:**

- Cấu hình `ufw` firewall: chỉ mở 80, 443, 22 ra ngoài. Các port nội bộ (8081, 8082, 5432) chỉ bind trên `127.0.0.1` hoặc Docker network.
- Sử dụng `logrotate` cho Docker container logs.
- Backup PostgreSQL bằng `pg_dump` theo lịch cron hàng ngày.
- Cân nhắc dùng managed PostgreSQL (AWS RDS, GCP Cloud SQL, Supabase) thay vì tự host khi load cao.

---

### 9.2 Windows (Development / On-premise Windows Server)

**Môi trường:** Windows 10/11 (dev) hoặc Windows Server 2022 (production)

**Yêu cầu:**

| Thành phần | Phiên bản |
|---|---|
| Docker Desktop | 4.x+ (WSL2 backend) |
| .NET SDK | 9.0+ |
| Python | 3.11+ |
| WSL2 | Ubuntu 22.04 distro |

**Lưu ý đặc thù Windows:**

- Docker Desktop với WSL2 backend là cách khuyến nghị — hiệu năng tốt hơn Hyper-V backend.
- File path trong Docker bind mounts: sử dụng forward slash (`/`) thay vì backslash.
- Cổng PostgreSQL 5432 có thể xung đột nếu đã có PostgreSQL local — đổi thành 5433 trong `.env`.
- Với Windows Server production: IIS có thể làm reverse proxy thay Nginx qua `Application Request Routing (ARR)` module.

**Windows Server — IIS Reverse Proxy:**

```xml
<!-- web.config — IIS ARR rule -->
<rewrite>
  <rules>
    <rule name="chatbot-man">
      <match url="^(?!api/agent)(.*)" />
      <action type="Rewrite" url="http://localhost:8081/{R:1}" />
    </rule>
    <rule name="chatbot-agent">
      <match url="^api/agent/(.*)" />
      <action type="Rewrite" url="http://localhost:8082/{R:1}" />
    </rule>
  </rules>
</rewrite>
```

**So sánh Ubuntu vs Windows cho production:**

| Tiêu chí | Ubuntu | Windows Server |
|---|---|---|
| Hiệu năng Docker | Tốt hơn (native kernel) | Chấp nhận được (WSL2) |
| Chi phí license | Miễn phí | Cần Windows Server license |
| Quen thuộc DevOps | Cao (CI/CD, Helm, K8s) | Thấp hơn |
| Tích hợp AD/LDAP | Qua LDAP connector | Native, dễ hơn |
| Khuyến nghị | ✅ Production server | Dev local / on-premise domain-joined |

---

## 10. Đánh giá Thuận lợi, Khó khăn & Hạn chế

Kiến trúc lai **.NET Core (chatbot-man) + Python (chatbot-agent)** mang lại những đánh đổi quan trọng mà team cần nhận thức rõ.

### 10.1 Thuận lợi

**Khai thác thế mạnh từng ngôn ngữ:**
- .NET Core 9 vượt trội về hiệu năng web, ecosystem xác thực (Identity, OAuth), ORM trưởng thành (EF Core), và tooling enterprise (Swagger, Health Checks, OpenTelemetry tích hợp sẵn).
- Python là ngôn ngữ thống trị trong AI/ML — LangGraph, LangChain, và toàn bộ MCP ecosystem được viết bằng Python. Dùng Python cho agent core loại bỏ hoàn toàn rủi ro tương thích và lag trong việc cập nhật thư viện AI.

**Phát huy năng lực hiện có của team:**
- Team .NET Core có thể tập trung vào phần họ giỏi nhất (chatbot-man) mà không cần học LangGraph.
- Kỹ sư Python chuyên tâm xây dựng agent, không bị phân tâm bởi RBAC hay UI.

**Khả năng mở rộng độc lập:**
- chatbot-agent có thể scale out (nhiều replicas) riêng khi tải AI tăng cao, không ảnh hưởng chatbot-man.
- chatbot-man có thể upgrade UI hoặc database schema mà không cần deploy lại agent.

**Tái sử dụng:**
- chatbot-agent là stateless service thuần túy — tương lai có thể tái sử dụng cho các ứng dụng khác không phải DMS (chatbot HR, chatbot tài liệu pháp lý...).

---

### 10.2 Khó khăn & Trở ngại

**Phức tạp vận hành (Operational Overhead):**
- Hai runtime khác nhau (.NET + Python) đồng nghĩa với hai Docker image, hai quy trình CI/CD build, hai bộ dependency quản lý (NuGet + pip/uv).
- Health check và monitoring phải bao phủ cả hai service — lỗi ở chatbot-agent không tự động báo lên chatbot-man nếu không có health check chủ động.

**Đồng bộ hóa API contract:**
- Mỗi lần thay đổi request/response schema giữa chatbot-man và chatbot-agent đòi hỏi cập nhật ở cả hai codebase. Nếu thiếu quy trình API versioning, sẽ dễ xảy ra breaking change.
- Khuyến nghị: Dùng OpenAPI spec của chatbot-agent làm "single source of truth" và sinh HTTP client cho chatbot-man bằng `NSwag` hoặc `Kiota`.

**Debugging phức tạp hơn:**
- Khi xảy ra lỗi trong một cuộc hội thoại, trace phải theo dõi qua ít nhất 3 hệ thống: chatbot-man logs (.NET) → chatbot-agent logs (Python) → MCP server logs (Python).
- Yêu cầu correlation ID được propagate nhất quán qua tất cả HTTP calls — cần implement từ đầu, không thể thêm sau.

**Bất đồng bộ trong SSE Forwarding:**
- chatbot-man phải forward SSE stream từ chatbot-agent đến browser mà không buffer toàn bộ response — cần xử lý đúng `async streaming` trong ASP.NET Core (`IAsyncEnumerable`, `StreamingResponse`). Đây là điểm kỹ thuật đòi hỏi kinh nghiệm.

**Onboarding và kiến thức phân tán:**
- Developer mới cần hiểu cả hai stack để debug end-to-end. Tài liệu kiến trúc và runbook vận hành là bắt buộc, không phải tùy chọn.

---

### 10.3 Hạn chế cần nhận thức

**Không phải giải pháp cho mọi bài toán:**
- Nếu trong tương lai cần nhúng AI agent sâu hơn vào logic nghiệp vụ .NET (ví dụ: agent tương tác trực tiếp với EF Core entities), ranh giới service hiện tại sẽ cản trở. Lúc đó cần xem xét [Semantic Kernel](https://github.com/microsoft/semantic-kernel) — thư viện AI agent của Microsoft viết bằng C#.

**Latency overhead nội bộ:**
- Mỗi tin nhắn đi qua thêm một HTTP hop (chatbot-man → chatbot-agent). Với mạng Docker nội bộ, overhead này nhỏ (< 1ms) nhưng cộng dồn trong conversation dài có nhiều tool calls.

**Đồng bộ phiên bản LLM client:**
- `langchain-openai` và `langchain-mcp-adapters` có chu kỳ phát hành nhanh và đôi khi có breaking changes. Cần pin version cụ thể trong `requirements.txt` và có quy trình upgrade có kiểm soát.

**Giới hạn của stateless agent:**
- chatbot-agent không có memory nội tại giữa các request — toàn bộ lịch sử phải truyền xuống mỗi lần. Với conversation rất dài (> 50 turns), kích thước payload tăng đáng kể và có thể vượt context window của LLM. Cần implement `trim_messages` hoặc conversation summarization ở chatbot-man.

---

## 11. Roadmap Triển khai

| Phase | Thành phần | Mục tiêu | Thời gian ước tính |
|---|---|---|---|
| **Phase 1** | chatbot-agent | Migrate từ `simple-chatbot-python`: tách agent core, loại bỏ SQLite, expose stateless SSE API | 2–3 ngày |
| **Phase 2** | chatbot-man (Domain + Infra) | Setup project structure, EF Core + PostgreSQL, migration scripts, repository layer | 2–3 ngày |
| **Phase 3** | chatbot-man (Application + Web) | Session API, Chat API controller, SSE forwarding, Chat UI (Razor) | 3–4 ngày |
| **Phase 4** | Authn/Authz | ASP.NET Core Identity, JWT, RBAC (user/admin), Admin panel | 2–3 ngày |
| **Phase 5** | Docker & Deploy | Docker Compose production config, Nginx setup, health checks, smoke tests | 1–2 ngày |
| **Phase 6** | Observability | Correlation ID, Serilog sinks, OpenTelemetry traces, alerting | 2–3 ngày |

**Tổng ước tính:** 12–18 ngày kỹ thuật cho bản production v1.0

---

## 12. Tài liệu Liên quan

| Tài liệu | Vị trí | Mô tả |
|---|---|---|
| Thử nghiệm chatbot Python | `docs/experiment-chatbot-ai-python.md` | Thiết kế kỹ thuật bản thử nghiệm |
| Ý tưởng AI Agent Demo | `docs/idea-AI-agent-Demo.md` | Kiến trúc tổng thể hệ thống AI Agent |
| DMS Engine API | `src/dms-engine/README.md` | API reference DMS Engine |
| OCR Service API | `src/ocr-service/README.md` | API reference OCR Service |
| DMS MCP Server | `src/dms-mcp/` | Cài đặt MCP server cho DMS |

---

*Tài liệu được biên soạn bởi đội ngũ kỹ thuật Cyber Eye, tháng 6/2026.*  
*AX Chatbot là sản phẩm của Cyber Eye — Beyond Your Eyes — cybereye.vn*
