## ADDED Requirements

### Requirement: Docker Compose stack đầy đủ cho production
`docker-compose.yml` SHALL định nghĩa tất cả services cần thiết cho AX Chatbot production: chatbot-man, chatbot-agent, chatbot-postgres, dms-engine, dms-mcp, ocr-service. Mỗi service SHALL có health check được cấu hình.

#### Scenario: Khởi động toàn bộ stack
- **WHEN** `docker compose up -d --build` được chạy từ thư mục gốc
- **THEN** tất cả services khởi động theo đúng thứ tự dependency (postgres trước chatbot-man, chatbot-agent, dms-engine)

#### Scenario: Health check tự động restart
- **WHEN** một service bị unhealthy (ví dụ chatbot-agent crash)
- **THEN** Docker tự động restart service đó theo restart policy `unless-stopped`

### Requirement: Cấu hình qua environment variables
Tất cả sensitive configuration SHALL được cung cấp qua environment variables từ file `.env`. Không SHALL hardcode credentials, API keys, hay connection strings trong Docker Compose hoặc source code.

#### Scenario: Chạy với file .env
- **WHEN** `.env` file tồn tại với POSTGRES_PASSWORD, JWT_SECRET, LLM_API_KEY được set
- **THEN** tất cả services nhận đúng config, không có giá trị mặc định không an toàn

#### Scenario: Thiếu biến môi trường bắt buộc
- **WHEN** biến bắt buộc như POSTGRES_PASSWORD không được set
- **THEN** service từ chối khởi động với error message rõ ràng

### Requirement: Network isolation
chatbot-man và chatbot-agent SHALL nằm trong Docker internal network và chỉ expose các ports cần thiết ra host. Port nội bộ (PostgreSQL 5432, chatbot-agent 8082) KHÔNG SHALL bind lên 0.0.0.0 trong production.

#### Scenario: chatbot-agent chỉ accessible từ chatbot-man
- **WHEN** external client cố gắng kết nối trực tiếp đến chatbot-agent :8082
- **THEN** kết nối bị từ chối (port không bind ra ngoài Docker network)

#### Scenario: chatbot-man accessible từ host
- **WHEN** browser truy cập http://localhost:8081
- **THEN** chatbot-man phản hồi (port 8081 được bind ra host)

### Requirement: PostgreSQL schema migration tự động
chatbot-man SHALL tự động chạy EF Core migrations khi khởi động nếu có pending migrations. Database SHALL được tạo tự động nếu chưa tồn tại.

#### Scenario: Migration tự động khi startup
- **WHEN** chatbot-man khởi động và có pending EF Core migrations
- **THEN** migrations được apply trước khi service bắt đầu nhận requests

#### Scenario: Migration thất bại
- **WHEN** migration script có lỗi (syntax error, constraint violation)
- **THEN** chatbot-man fail fast với error log chi tiết, không tiếp tục startup

### Requirement: Structured logging và health checks
chatbot-man SHALL cung cấp endpoint `/health` với health checks cho PostgreSQL và chatbot-agent. chatbot-agent SHALL có endpoint `/health`. Logs SHALL ở định dạng structured JSON (production) hoặc console (development).

#### Scenario: Health check endpoint chatbot-man
- **WHEN** GET /health được gọi
- **THEN** trả về HTTP 200 với trạng thái PostgreSQL connection và chatbot-agent reachability

#### Scenario: Logs trong production format
- **WHEN** chatbot-man chạy với ASPNETCORE_ENVIRONMENT=Production
- **THEN** logs xuất ra stdout dạng JSON với timestamp, level, message, và correlation ID

### Requirement: .env.example file
Repository SHALL có file `.env.example` chứa tất cả biến môi trường cần thiết với giá trị placeholder, giúp developer setup nhanh.

#### Scenario: Developer setup lần đầu
- **WHEN** developer copy `.env.example` thành `.env` và điền values
- **THEN** `docker compose up -d` chạy thành công với tất cả services healthy

#### Scenario: .env.example không có secrets thật
- **WHEN** .env.example được commit vào git
- **THEN** tất cả sensitive values là placeholders (e.g., "your-secret-here"), không phải credentials thật
