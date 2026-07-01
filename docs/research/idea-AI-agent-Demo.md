# Ý tưởng xây dựng AI Agent Demo
**Tổ chức:** Cyber Eye — Beyond Your Eyes  
**Phiên bản:** 1.0  
**Ngày:** Tháng 5, 2026  
**Mục tiêu:** POC hệ thống AI Agent cho bài toán OCR & DMS — từ Single Agent đến Multi-Agent

---

## 1. Tổng quan & Mục tiêu

### 1.1 Mục tiêu chiến lược

Dự án này nhằm hai mục đích song song và không tách rời nhau:

**Mục tiêu sản phẩm:** Chứng minh (POC) rằng AI Agent có thể nâng cao đáng kể chất lượng và tính năng của hai sản phẩm cốt lõi hiện có tại Cyber Eye là hệ thống OCR và hệ thống DMS — vượt ra ngoài giới hạn của automation truyền thống.

**Mục tiêu học tập:** Giúp team kỹ thuật làm chủ toàn bộ vòng đời phát triển một hệ thống AI Agent — từ thiết kế MCP server, viết ReAct agent đơn, đến điều phối multi-agent — để sẵn sàng cho các dự án production thực tế trong tương lai.

### 1.2 Nguyên tắc thiết kế

- **Real over Mock:** Mọi service đều chạy thật, không dùng mockup data. Điều này đảm bảo demo có giá trị học tập lâu dài và có thể dùng làm baseline cho production.
- **Tách biệt rõ ràng hai mảng:** MCP (infrastructure layer) và Agent (intelligence layer) được xây dựng và kiểm thử độc lập trước khi kết hợp.
- **Tăng dần độ phức tạp:** Single agent trước, multi-agent sau. Mỗi bước đều có output cụ thể và đo lường được.
- **Lightweight:** Ưu tiên open source và mô hình nhẹ để team có thể chạy local, không phụ thuộc cloud API trong giai đoạn học.

---

## 2. Kiến trúc tổng thể

Hệ thống được tổ chức thành ba tầng độc lập, kết nối theo chiều dọc:

```
┌─────────────────────────────────────────────────────────┐
│                  AGENT LAYER                            │
│   Single Agent (Phase 2)  →  Multi-Agent (Phase 3)     │
│   Framework: LangGraph hoặc CrewAI                      │
└────────────────────┬────────────────────────────────────┘
                     │ giao tiếp qua MCP protocol
┌────────────────────▼────────────────────────────────────┐
│                  MCP LAYER                              │
│   MCP Server #1: OCR        MCP Server #2: DMS          │
│   (contract-ocr-mcp)        (contract-dms-mcp)          │
└────────────────────┬────────────────────────────────────┘
                     │ gọi HTTP API
┌────────────────────▼────────────────────────────────────┐
│               SERVICE LAYER (Microservices)             │
│   OCR Service                DMS Engine                 │
│   (Python + OSS models)      (ASP.NET Core + EF + SQLite) │
└─────────────────────────────────────────────────────────┘
```

Ba tầng này được xây dựng theo thứ tự từ dưới lên: Service Layer → MCP Layer → Agent Layer. Mỗi tầng có thể kiểm thử độc lập trước khi tầng trên được xây dựng.

---

## 3. Tầng 1 — Service Layer (Microservices thực tế)

### 3.1 OCR Microservice

**Vai trò:** Cung cấp khả năng trích xuất nội dung từ tài liệu dưới dạng PDF hoặc scanned image thông qua HTTP API.

**Đặc điểm kỹ thuật:**
- Ngôn ngữ: Python
- Mô hình OCR: open source, lightweight — ưu tiên chạy được local không cần GPU (Tesseract, EasyOCR, hoặc tương đương)
- Đầu vào: file PDF hoặc image (JPEG/PNG)
- Đầu ra: văn bản thô đã trích xuất, kèm confidence score theo từng vùng hoặc toàn trang

**API cần có:**
- `POST /extract` — nhận file, trả về text và confidence
- `POST /extract-structured` — nhận file, trả về text đã phân vùng theo cấu trúc (header, bảng, đoạn văn)
- `GET /health` — kiểm tra trạng thái service

**Lý do xây thật thay vì mock:** Chất lượng OCR thực tế (confidence score không đồng đều, một số vùng mờ, encoding tiếng Việt...) chính là đầu vào thực tế mà agent phải học cách xử lý. Mock data sẽ không tạo ra được các edge case quan trọng này.

---

### 3.2 DMS Engine

**Vai trò:** Cung cấp hệ thống quản lý tài liệu đơn giản với đầy đủ vòng đời tài liệu — tiếp nhận, lưu trữ, tìm kiếm và truy xuất.

**Đặc điểm kỹ thuật:**
- Nền tảng: ASP.NET Core Web API (.NET 9)
- Data access: Entity Framework Core (Code First)
- Database: SQLite — đơn giản, không cần server, dễ reset khi demo
- Lưu trữ file: local filesystem, tổ chức theo thư mục theo ngày/loại
- Ghi chú: DMS layer không dùng Python, chỉ tích hợp OCR engine qua HTTP (`OCR_ENGINE_URL`)

**Schema tài liệu tối thiểu:**
- `document_id`, `filename`, `file_path`, `document_type`
- `status` (pending / processing / completed / failed)
- `extracted_text`, `confidence_score`
- `entities` (JSON: tên, ngày, số tiền, các thực thể được trích xuất)
- `metadata` (JSON: mở rộng tùy nhu cầu)
- `created_at`, `updated_at`

**API cần có:**
- `POST /documents` — tiếp nhận tài liệu mới
- `GET /documents` — liệt kê tài liệu, hỗ trợ filter theo status, type
- `GET /documents/{id}` — lấy chi tiết một tài liệu
- `PATCH /documents/{id}` — cập nhật trạng thái hoặc metadata
- `DELETE /documents/{id}` — xóa tài liệu
- `GET /documents/search?q=...` — tìm kiếm full-text theo nội dung đã trích xuất

**Lý do chọn SQLite + EF Core:** Đủ cho mục tiêu demo và học tập, không tốn thời gian setup, nhưng vẫn có migration pipeline rõ ràng. Khi chuyển sang production, có thể chuyển sang PostgreSQL qua provider EF Core với chi phí refactor thấp.

---

## 4. Tầng 2 — MCP Layer

Hai MCP server đóng vai trò là "cổng kết nối chuẩn hóa" giữa AI Agent và các service thực tế bên dưới. Agent không gọi trực tiếp HTTP API — nó gọi qua MCP tools, và MCP server chịu trách nhiệm dịch sang HTTP calls.

### 4.1 MCP Server #1: `ocr-mcp`

**Mục tiêu học tập khi xây server này:** Hiểu cách thiết kế tool schema — đặc biệt là quyết định granularity: nên tách thành nhiều tool nhỏ hay gộp thành tool lớn hơn.

**Tools:**

| Tool | Input | Output | Ghi chú |
|---|---|---|---|
| `extract_text` | file_path | text, confidence | Gọi OCR service, trả về raw |
| `extract_structured` | file_path | sections[], tables[] | Trả về theo cấu trúc vùng |
| `assess_quality` | file_path hoặc text | quality_score, issues[] | Đánh giá chất lượng đầu vào |

**Resources:**
- `ocr://supported-formats` — danh sách định dạng file được hỗ trợ
- `ocr://quality-thresholds` — ngưỡng confidence để phân loại: tốt / trung bình / cần review

**Điểm kỹ thuật cần học khi xây server này:**
- Cách định nghĩa tool schema bằng JSON Schema (kiểu dữ liệu, required fields, description)
- Cách handle file path an toàn trong MCP context
- Cách trả về error có ý nghĩa để agent có thể tự phục hồi

---

### 4.2 MCP Server #2: `dms-mcp`

**Trạng thái:** ✅ Đã xây dựng hoàn thiện (`src/dms-mcp/`).

**Mục tiêu học tập khi xây server này:** Hiểu cách MCP server quản lý state và side effects — khác với `ocr-mcp` thuần stateless, `dms-mcp` thực sự thay đổi dữ liệu trong DB. Ngoài ra, server này minh họa rõ ranh giới thiết kế giữa Tool (ghi/thay đổi state), Resource (chỉ đọc), và Prompt (template reasoning).

#### Tools (9 tools — chia theo 3 module)

**`tools/documents.py` — Đọc và cập nhật tài liệu:**

| Tool | Input chính | Output | Ghi chú |
|---|---|---|---|
| `list_pending_documents` | `limit`, `offset`, `doc_type`, `sort_by`, `sort_order` | `{ items, total, limit, offset }` | Chỉ trả về `status=needs_review`; hỗ trợ phân trang và lọc theo loại |
| `get_document_for_review` | `document_id` | Document record + `text_quality_hint` | Tính `diacritic_ratio` và `quality_level` tại chỗ cho agent quyết định |
| `update_document_text` | `document_id`, `corrected_text`, `correction_note?` | `{ id, status, text_length_before, text_length_after }` | Ghi lại `correction_note` vào `metadata` để truy vết |
| `update_document_metadata` | `document_id`, `doc_type?`, `entities?` | `{ id, status, updated_at }` | Chỉ cập nhật field được truyền vào; không ghi đè field còn lại |
| `update_document_summary` | `document_id`, `summary_text` | `{ id, status, summary_length }` | Lưu tóm tắt AI vào `summarized_text`; validate non-empty |

**`tools/workflow.py` — Phê duyệt / từ chối:**

| Tool | Input chính | Output | Ghi chú |
|---|---|---|---|
| `approve_document` | `document_id` | `{ id, status: "completed", approved_at }` | Idempotent — an toàn gọi nhiều lần |
| `reject_document` | `document_id`, `reason` | `{ id, status: "failed", reason }` | `reason` bắt buộc, lưu vào `metadata.rejection_reason` |

**`tools/stats.py` — Thống kê và tìm kiếm:**

| Tool | Input chính | Output | Ghi chú |
|---|---|---|---|
| `get_document_statistics` | _(none)_ | `{ total, by_status, last_updated }` | Đếm theo 5 trạng thái: `pending / processing / needs_review / completed / failed` |
| `search_documents` | `query`, `limit`, `offset` | `{ results, total }` | Full-text search; chỉ tìm trên tài liệu `status=completed` |

#### Prompts (4 prompts — `prompts/review.py`)

| Prompt | Arguments | Mô tả |
|---|---|---|
| `review_assistant_system` | _(none)_ | System prompt cấu hình agent thành DMS Review Assistant với quy trình và ngưỡng chất lượng nhúng sẵn |
| `correct_vietnamese_text` | `raw_text`, `filename` | Yêu cầu LLM phục hồi dấu tiếng Việt bị mất; trả về đúng văn bản, không giải thích |
| `extract_document_metadata` | `corrected_text` | Yêu cầu LLM trả về JSON với: `doc_type`, `so_hieu`, `ngay_ban_hanh`, `co_quan_ban_hanh`, `trich_yeu`, `tu_khoa` |
| `summarize_document_content` | `corrected_text`, `doc_type?` | Yêu cầu LLM viết tóm tắt 3–5 câu bằng tiếng Việt; kết quả dùng làm input cho `update_document_summary` |

#### Resources (4 resources — `resources/dms.py`)

| URI | Mô tả |
|---|---|
| `dms://queue/needs_review` | Danh sách tóm tắt tài liệu chờ review kèm `quality_level` đã tính sẵn — để agent triage mà không cần fetch từng document |
| `dms://document/{document_id}` | Chi tiết đầy đủ một tài liệu + `text_quality_hint`; giống output của `get_document_for_review` |
| `dms://statistics` | Tổng hợp số lượng tài liệu theo 5 trạng thái |
| `dms://config/quality_thresholds` | Cấu hình ngưỡng diacritic ratio (static JSON, đọc từ `config.py`) |

#### Module chất lượng tiếng Việt (`quality/detector.py`)

`dms-mcp` tích hợp bộ đánh giá chất lượng OCR tiếng Việt dựa trên **diacritic ratio** — tỉ lệ ký tự alpha mang dấu / tổng ký tự alpha (chuẩn hóa NFKD):

| `quality_level` | `diacritic_ratio` | Hành động agent |
|---|---|---|
| `good` | ≥ 0.20 | Approve trực tiếp sau khi trích xuất metadata |
| `degraded` | 0.08–0.19 | Hiệu chỉnh dấu trước khi approve |
| `poor` | < 0.08 | Hiệu chỉnh, hoặc reject nếu không đọc được |

Ngưỡng được cấu hình tập trung tại `config.py` (`QUALITY_THRESHOLD_GOOD = 0.20`, `QUALITY_THRESHOLD_DEGRADED = 0.08`), calibrated trên văn bản hành chính tiếng Việt thực tế.

#### Luồng review điển hình

```
agent → list_pending_documents()              # Khám phá queue
agent → get_document_for_review(id)           # Đọc nội dung + quality_level
  if quality_level in ("poor", "degraded"):
    agent → [prompt] correct_vietnamese_text
    agent → update_document_text(id, corrected_text, correction_note)
agent → [prompt] summarize_document_content
agent → update_document_summary(id, summary)
agent → [prompt] extract_document_metadata
agent → update_document_metadata(id, doc_type, entities)
agent → approve_document(id)                  # Hoàn thành chu kỳ review
```

#### Điểm kỹ thuật đã triển khai

- **Tool annotations chuẩn MCP:** Mọi tool khai báo chính xác `readOnlyHint`, `destructiveHint`, `idempotentHint` — agent framework có thể dùng để tối ưu retry strategy.
- **Error response có hành động:** Mọi lỗi trả về `{ status, reason, suggestion }` để agent tự phục hồi thay vì bị block.
- **Ranh giới Tool vs Resource:** Tools thay đổi state (PATCH, side effects); Resources chỉ đọc (GET, safe to cache).
- **Thiết kế URI template:** `dms://document/{document_id}` là parameterized resource, khác với `dms://statistics` là static resource.

---

## 5. Tầng 3 — Agent Layer

### 5.1 Lựa chọn framework: LangGraph vs CrewAI

Đây là quyết định quan trọng nhất của tầng Agent. Sau khi phân tích:

**LangGraph — phù hợp hơn cho mục tiêu học tập của dự án này vì:**
- Buộc bạn hiểu rõ từng bước của ReAct loop — graph nodes, edges, state schema
- Conditional routing tường minh: dễ quan sát agent đang "nghĩ" gì ở mỗi bước
- State management rõ ràng — bạn thấy data chạy qua các node như thế nào
- Human-in-the-loop checkpoint được hỗ trợ natively — quan trọng cho bài toán review tài liệu
- Phù hợp khi workflow có nhiều điều kiện rẽ nhánh dựa trên quality score

**CrewAI — có thể dùng ở Phase 3 để so sánh:**
- Dễ define agents theo roles (OCR Specialist, DMS Librarian, QA Reviewer)
- Tốt cho giai đoạn multi-agent vì abstraction cao hơn
- Nhược điểm: ít control hơn, khó debug khi cần hiểu sâu

**Khuyến nghị:** Dùng LangGraph cho Phase 2 (single agent) và đầu Phase 3. Sau đó thử refactor 1 workflow bằng CrewAI để so sánh trực tiếp — đây là bài học có giá trị cao.

---

### 5.2 Phase 2: Single Agent — "Document Intake Agent"

**Bài toán cụ thể:** Người dùng đưa vào một file tài liệu (PDF hoặc ảnh scan) và yêu cầu agent xử lý và lưu vào kho. Agent phải tự quyết định làm gì, theo thứ tự gì, và xử lý như thế nào khi có vấn đề.

**Luồng ReAct điển hình:**

```
Input: "Lưu file hóa đơn này vào hệ thống: invoice_abc_052026.pdf"

[THINK] Cần đăng ký tài liệu vào DMS trước, sau đó chạy OCR.
[ACT]   dms-mcp → register_document(filename, type="invoice")
[OBS]   document_id = "DOC-2026-0041", status = "pending"

[THINK] Đã có document_id. Tiến hành trích xuất nội dung.
[ACT]   ocr-mcp → extract_text("invoice_abc_052026.pdf")
[OBS]   text = "...", confidence = 0.73

[THINK] Confidence 0.73 — thấp hơn ngưỡng 0.85. Thử extract_structured xem có cải thiện không.
[ACT]   ocr-mcp → extract_structured("invoice_abc_052026.pdf")
[OBS]   structured_result = {header: conf 0.91, table: conf 0.68, footer: conf 0.72}

[THINK] Header đọc tốt (0.91), nhưng bảng số liệu confidence thấp (0.68).
         Sẽ lưu những gì đọc được, đánh dấu cần human review cho phần bảng.
[ACT]   dms-mcp → update_document(id, extracted_text, confidence, status="needs_review",
                                   review_note="Bảng số liệu confidence thấp (0.68)")
[OBS]   Cập nhật thành công.

[FINAL] "Đã lưu hóa đơn vào kho (DOC-2026-0041). Nội dung văn bản trích xuất tốt.
         Lưu ý: bảng số liệu có chất lượng thấp (confidence 0.68) — cần kiểm tra thủ công."
```

**Điều agent học được khi chạy workflow này không phải từ instruction cứng — nó học từ kết quả tool call.** Đây là điểm mấu chốt để phân biệt agent thật với automation.

**Các scenario cần test ở Phase 2:**
- File OCR rõ ràng — xử lý trơn tru, không cần intervention
- File mờ hoặc nghiêng — agent tự retry với strategy khác
- File không phải tài liệu — agent nhận ra và báo lỗi có nghĩa
- DMS engine tạm thời không phản hồi — agent xử lý lỗi gracefully

---

### 5.3 Phase 3: Multi-Agent — "Smart Document Processing System"

**Bài toán nâng cao:** Xử lý một lô tài liệu hỗn hợp (nhiều loại, nhiều chất lượng) và tạo ra báo cáo tổng hợp với khuyến nghị xử lý.

**Kiến trúc multi-agent:**

```
┌──────────────────────────────────────────────────────┐
│                SUPERVISOR AGENT                      │
│   - Nhận yêu cầu, lập kế hoạch tổng thể             │
│   - Phân công task cho sub-agents                    │
│   - Tổng hợp kết quả và sinh báo cáo cuối           │
└──────┬──────────────┬──────────────┬─────────────────┘
       │              │              │
       ▼              ▼              ▼
┌──────────┐   ┌──────────┐   ┌──────────────┐
│  OCR     │   │  DMS     │   │  QA REVIEWER │
│  AGENT   │   │  AGENT   │   │  AGENT       │
│          │   │          │   │              │
│ Chuyên   │   │ Chuyên   │   │ Đánh giá     │
│ trích    │   │ quản lý  │   │ tổng thể,    │
│ xuất     │   │ lưu trữ  │   │ lên kế hoạch │
│ nội dung │   │ & index  │   │ review queue │
└────┬─────┘   └────┬─────┘   └──────┬───────┘
     │              │                │
     └──────────────▼────────────────┘
                MCP Layer
         (ocr-mcp + dms-mcp)
```

**Vai trò từng agent:**

*OCR Agent* — chuyên gia về xử lý tài liệu. Biết khi nào nên dùng `extract_text` vs `extract_structured`, biết đánh giá chất lượng và quyết định có cần retry không.

*DMS Agent* — chuyên gia về quản lý kho. Biết cách phân loại tài liệu, cập nhật metadata đúng cách, duy trì tính nhất quán của dữ liệu trong DB.

*QA Reviewer Agent* — chuyên gia về chất lượng. Nhìn toàn bộ kết quả sau khi OCR và DMS Agent hoàn thành, đánh giá batch, tạo review queue có ưu tiên, và quyết định gì cần escalate lên human.

*Supervisor Agent* — không làm việc trực tiếp với tools. Nó chỉ lập kế hoạch, điều phối, và tổng hợp.

**Điểm học tập quan trọng nhất của Phase 3:** Sự khác biệt giữa Supervisor thật sự (ra quyết định dựa trên kết quả) và Supervisor giả (chỉ gọi các agent theo thứ tự cố định). Demo cần thể hiện được Supervisor phản ứng khác nhau tùy vào kết quả thực tế của từng batch.

---

## 6. Memory Architecture

Memory là thành phần quan trọng để agent ở Phase 3 hoạt động thông minh hơn Phase 2 — không chỉ xử lý tài liệu một lần mà còn học từ lịch sử.

### Short-term Memory (trong 1 phiên làm việc)
Được implement thông qua LangGraph state — là dictionary truyền qua các nodes trong graph. Lưu: file hiện tại đang xử lý, các document_id đã tạo trong phiên, intermediate results, error log trong phiên.

Không cần persist — tự clear khi workflow kết thúc.

### Long-term Memory (persist qua nhiều phiên)
Được implement qua một bảng riêng trong SQLite của DMS Engine — không cần vector database ở giai đoạn đầu.

Lưu: thống kê chất lượng OCR theo loại tài liệu, pattern lỗi thường gặp, ngưỡng confidence thực tế đã quan sát. Agent có thể query để so sánh: *"Hóa đơn từ nhà cung cấp này thường có confidence bao nhiêu?"*

**Quyết định về vector DB:** Không đưa vào scope của POC này. Vector embedding và semantic search là bước tiếp theo sau khi team đã nắm chắc ReAct loop và MCP. Thêm vào sẽ làm phức tạp không cần thiết trong timeframe 1 tuần.

---

## 7. Kịch bản Demo End-to-End

Dưới đây là kịch bản minh họa toàn bộ hệ thống sau khi hoàn thành Phase 3.

**Tình huống:** Kế toán gửi vào một thư mục gồm 5 tài liệu từ đợt thanh toán tháng 5 — hỗn hợp hóa đơn và biên bản nghiệm thu, chất lượng scan khác nhau.

```
User: "Xử lý 5 tài liệu trong thư mục /incoming/may2026 và cho tôi biết kết quả"

Supervisor: Phân tích yêu cầu → lập kế hoạch batch processing

OCR Agent (parallel):
  - DOC-001: invoice, confidence 0.94 → pass
  - DOC-002: invoice, confidence 0.71 → cần review
  - DOC-003: acceptance, confidence 0.88 → pass
  - DOC-004: acceptance, confidence 0.55 → fail, file quá mờ
  - DOC-005: invoice, confidence 0.91 → pass

DMS Agent:
  - Đăng ký và lưu 4 tài liệu (bỏ DOC-004 vì confidence quá thấp)
  - Phân loại đúng loại, cập nhật status

QA Reviewer Agent:
  - DOC-002: đưa vào review queue — ưu tiên medium (confidence 0.71)
  - DOC-004: đưa vào reject queue — yêu cầu scan lại
  - 3 tài liệu còn lại: approved

Supervisor tổng hợp:
  "Đã xử lý 5/5 tài liệu.
   ✅ 3 tài liệu: lưu thành công, sẵn sàng sử dụng
   ⚠️ 1 tài liệu (DOC-002): lưu tạm, cần review bảng số liệu
   ❌ 1 tài liệu (DOC-004): cần scan lại, ảnh quá mờ để OCR
   
   Review queue đã được cập nhật. Ước tính 15 phút để xử lý thủ công phần còn lại."
```

Đây là output mà một hệ thống automation truyền thống không thể tạo ra — vì nó đòi hỏi khả năng đánh giá, phân loại ưu tiên, và diễn giải kết quả bằng ngôn ngữ tự nhiên.

---

## 8. Lộ trình triển khai

### Phase 1 — Service & MCP Layer (Ngày 1–3)

| Công việc | Output kiểm tra |
|---|---|
| Xây OCR Microservice với Tesseract hoặc EasyOCR | `POST /extract` trả về text và confidence score thật |
| Xây DMS Engine (ASP.NET Core + EF Core + SQLite) | CRUD API hoạt động, dữ liệu persist sau khi restart |
| Viết `ocr-mcp` | Test được qua MCP Inspector, 3 tools hoạt động |
| Viết `dms-mcp` | Test được qua MCP Inspector, 6 tools hoạt động |

### Phase 2 — Single Agent (Ngày 4–5)

| Công việc | Output kiểm tra |
|---|---|
| Setup LangGraph project | Graph chạy được, state truyền qua nodes |
| Implement Document Intake Agent | Xử lý được 3 scenario: tốt / trung bình / lỗi |
| Test ReAct loop với file thật | Quan sát được trace đầy đủ — Thought / Action / Observation |
| Handle edge cases | Agent không crash khi service lỗi |

### Phase 3 — Multi-Agent (Ngày 6–7)

| Công việc | Output kiểm tra |
|---|---|
| Refactor thành 3 sub-agents + Supervisor | Mỗi agent có role rõ ràng, không overlap |
| Implement Supervisor orchestration | Supervisor phân công dựa trên content, không phải hardcode |
| Test kịch bản batch 5 tài liệu | Demo end-to-end hoàn chỉnh |
| So sánh LangGraph vs CrewAI (optional) | Ghi lại nhận xét trực tiếp từ trải nghiệm |

---

## 9. Định nghĩa "Thành công" cho POC

POC này được coi là thành công khi đạt được cả 3 tiêu chí sau:

**Tiêu chí kỹ thuật:** Agent xử lý đúng cả 3 loại scenario (file tốt, file kém chất lượng, file lỗi) mà không cần thay đổi code — chỉ dựa trên reasoning từ tool outputs.

**Tiêu chí học tập:** Team có thể giải thích tại sao agent chọn gọi tool X trước tool Y trong một trace cụ thể — tức là hiểu reasoning của agent, không chỉ chạy được.

**Tiêu chí sản phẩm:** Demo thể hiện được ít nhất 2 điểm mà OCR/DMS truyền thống không làm được: (1) tự quyết định retry khi confidence thấp, (2) tổng hợp kết quả batch bằng ngôn ngữ tự nhiên với khuyến nghị cụ thể.

---

## 10. Rủi ro và cách xử lý

| Rủi ro | Khả năng xảy ra | Cách xử lý |
|---|---|---|
| OCR model cho kết quả quá tệ với tài liệu tiếng Việt | Cao | Chuẩn bị sẵn bộ tài liệu test đa dạng; chấp nhận confidence thấp là input thực tế |
| LangGraph graph quá phức tạp, khó debug | Trung | Bắt đầu với linear graph, thêm conditional routing dần |
| MCP server schema thiết kế sai → phải refactor giữa chừng | Trung | Sketch tool schema trên giấy trước khi code; test tool schema với MCP Inspector sớm |
| Agent đi vào vòng lặp retry không thoát | Thấp | Đặt `max_iterations=10` hardcode ngay từ đầu |
| Timeframe 1 tuần không đủ cho Phase 3 | Trung | Phase 3 là optional stretch goal; Phase 2 hoàn chỉnh là đủ để đạt mục tiêu học tập cốt lõi |

---

*Tài liệu được biên soạn bởi đội ngũ kỹ thuật Cyber Eye, tháng 5/2026.*  
*Cyber Eye — Beyond Your Eyes — cybereye.vn*
