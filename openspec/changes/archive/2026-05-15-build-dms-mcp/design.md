## Context

Hệ thống DMS hiện tại gồm DMS Engine (ASP.NET Core + SQLite) và OCR Service (Python + PaddleOCR). DMS Engine cung cấp REST API tại `:8080`, OCR Service tại `:8000`. AI agent (LangGraph) cần tương tác với DMS để list, review, correct, approve tài liệu — nhưng hiện tại không có giao diện chuẩn hóa nào giữa agent và DMS.

MCP (Model Context Protocol) là chuẩn giao tiếp giữa LLM/agent và external systems. `dms-mcp` sẽ là MCP server đóng vai trò adapter, che giấu REST API nội bộ của DMS Engine và expose semantic tools + prompts mà LLM có thể reasoning trực tiếp.

Đồng thời, logic tự động quyết định trạng thái tài liệu dựa trên confidence PaddleOCR trong `OcrService.cs` cần được thay đổi vì confidence OCR tiếng Việt của PaddleOCR không đáng tin cậy (báo >0.9 nhưng text mất hoàn toàn dấu).

## Goals / Non-Goals

**Goals:**
- Build `dms-mcp` FastMCP server với 8 tools, 3 prompts, 4 resources cho agent tương tác DMS
- Tích hợp tính toán `text_quality_hint` (diacritic ratio) trong MCP server
- Sửa DMS Engine: PATCH `extracted_text` + luôn set `needs_review` sau OCR thành công
- Hỗ trợ cả Streamable-HTTP transport (Docker) và stdio transport (local dev / VS Code)
- Đặt mã nguồn tại `src/dms-mcp/`

**Non-Goals:**
- Build DMS Review Agent (LangGraph) — đây là scope riêng
- Build Chainlit chatbot UI
- Thay đổi OCR Service
- Thêm authentication cho MCP server (demo scope)

## Decisions

### D1: FastMCP thay vì MCP SDK thuần

**Quyết định:** Dùng `fastmcp` Python library.

**Lý do:** FastMCP cung cấp decorator-based API (`@mcp.tool`, `@mcp.prompt`, `@mcp.resource`) giúp định nghĩa tools nhanh hơn nhiều so với MCP SDK thuần. Hỗ trợ cả stdio và Streamable-HTTP transport. Phù hợp với scope demo.

**Thay thế đã xem xét:** `mcp` SDK thuần — verbose hơn, overhead nhiều hơn cho số lượng tools nhỏ.

---

### D2: `dms-mcp` gọi DMS Engine qua HTTP, không truy cập DB trực tiếp

**Quyết định:** `dms-mcp` chỉ giao tiếp với DMS Engine qua `DMS_ENGINE_URL` (HTTP), không kết nối SQLite trực tiếp.

**Lý do:** Tách biệt concerns — DMS Engine là single source of truth. Tránh race condition khi nhiều service cùng ghi DB. Dễ deploy độc lập.

**Trade-off:** Thêm một network hop. Chấp nhận được vì đây là demo, không cần ultra-low latency.

---

### D3: `text_quality_hint` tính trong MCP server, không phải agent

**Quyết định:** `get_document_for_review` tool tính `diacritic_ratio` và trả về `text_quality_hint` object ngay trong response.

**Lý do:** Agent không nên tự tính toán numeric heuristics — đó là implementation detail. MCP server tính sẵn và đưa ra `quality_level` enum (`good`/`degraded`/`poor`) để agent reasoning. Giảm token consumption và risk of miscalculation phía agent.

**Ngưỡng:**
```
ratio ≥ 0.35  → "good"
0.15 ≤ r < 0.35 → "degraded"
ratio < 0.15  → "poor"
```

---

### D4: DMS Engine luôn set `needs_review` sau OCR thành công

**Quyết định:** Thay thế logic confidence threshold trong `OcrService.cs` — sau khi OCR thành công, luôn set `status = "needs_review"` bất kể confidence.

**Lý do:** PaddleOCR confidence score không phản ánh chất lượng tiếng Việt. Tài liệu có confidence 0.93 nhưng mất hoàn toàn dấu là trường hợp thực tế đã quan sát được với file mẫu. Agent sẽ là người quyết định approve sau khi review.

**Breaking change:** Trước đây upload file có thể ra `completed` (confidence ≥ 0.85). Nay luôn ra `needs_review`.

---

### D5: Cho phép PATCH `extracted_text` trong DocumentsController

**Quyết định:** Thêm `extracted_text` vào danh sách fields được phép cập nhật trong PATCH endpoint của DMS Engine.

**Lý do:** Agent cần ghi kết quả correction tiếng Việt ngược lại DB. Đây là thay đổi tối thiểu, backward-compatible.

---

### D6: Cấu trúc thư mục `src/dms-mcp/`

```
src/dms-mcp/
  __init__.py
  main.py          # FastMCP server entry point (stdio + HTTP)
  config.py        # Env vars, constants
  client.py        # httpx client wrapper cho DMS Engine API
  tools/
    documents.py   # list_pending, get_document_for_review, update_text, update_metadata
    workflow.py    # approve_document, reject_document
    stats.py       # get_document_statistics, search_documents
  prompts/
    review.py      # review_assistant_system, correct_vietnamese_text, extract_document_metadata
  resources/
    dms.py         # dms://queue/needs_review, dms://document/{id}, dms://statistics, dms://config/quality_thresholds
  quality/
    detector.py    # diacritic_ratio calculation + text_quality_hint
  requirements.txt
  Dockerfile
  README.md
```

## Risks / Trade-offs

- **[Risk] DMS Engine không available** → `dms-mcp` trả về lỗi rõ ràng từ tool call. Agent sẽ nhận `isError: true` trong tool response và báo cáo cho user. Mitigation: health check endpoint trong `dms-mcp`.

- **[Risk] PATCH `extracted_text` với text rất lớn** → SQLite TEXT column không có giới hạn thực tế, chấp nhận được. Mitigation: giới hạn request body size ở DMS Engine layer.

- **[Risk] diacritic_ratio không chính xác với tài liệu tiếng Anh/số** → Tài liệu chủ yếu là số/ký tự đặc biệt sẽ bị báo `poor` sai. Mitigation: tài liệu demo đều là văn bản hành chính tiếng Việt; có thể refine sau.

- **[Trade-off] Streamable-HTTP vs SSE transport** → FastMCP hỗ trợ cả hai. Chọn Streamable-HTTP (MCP 2025-03-26 spec) là default cho Docker deployment vì client support rộng hơn.

## Migration Plan

1. Sửa `OcrService.cs` và `DocumentsController.cs` trong DMS Engine
2. Deploy lại DMS Engine — documents hiện có status `completed` không bị ảnh hưởng, chỉ documents mới upload sau sẽ ra `needs_review`
3. Build và test `dms-mcp` service độc lập với MCP Inspector
4. Thêm `dms-mcp` vào `docker-compose.yml`
5. Chạy `docker compose up` — verify tool calls hoạt động end-to-end

**Rollback:** Revert `OcrService.cs` để restore confidence threshold logic. `dms-mcp` là additive service, remove khỏi docker-compose nếu cần.

## Open Questions

- FastMCP version nào stable nhất hiện tại? (cần verify `pip install fastmcp` version)
- DMS Engine có cần thêm index trên cột `status` cho performance query `needs_review` không? (hiện SQLite, lượng data nhỏ nên chưa critical)
