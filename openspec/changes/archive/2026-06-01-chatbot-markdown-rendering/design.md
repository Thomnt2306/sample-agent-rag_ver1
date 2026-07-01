## Context

Chatbot `src/experiment/simple-chatbot-python/` đã hoạt động đầy đủ: SSE streaming, tool call disclosure, session management. Frontend thuần HTML/Vanilla JS, không dùng framework. LLM trả về markdown nhưng frontend đang dùng `textContent` (plain text) thay vì `innerHTML` (HTML rendered).

## Goals / Non-Goals

**Goals:**
- Render markdown từ LLM thành HTML trong assistant bubbles.
- Streaming vẫn mượt — không flicker layout khi nhận từng token.
- Syntax highlight cho code blocks.
- An toàn XSS — sanitize HTML trước khi inject vào DOM.
- Không thay đổi backend, không thêm build step, không framework frontend.

**Non-Goals:**
- Không render markdown trong user bubbles (user nhập plain text).
- Không render markdown bên trong tool call disclosure panels.
- Không thêm Markdown editor cho input.
- Không custom theme cho highlight.js (dùng theme mặc định phù hợp light mode).

## Decisions

### D1: Thư viện markdown — marked.js
**Chọn**: `marked.js` (CDN, ~15kB gzip).  
**Lý do**: API đơn giản (`marked.parse(text)`), không cần config, render nhanh, hỗ trợ GFM (GitHub Flavored Markdown — tables, strikethrough, task lists). Các thay thế:
- `markdown-it`: Tốt hơn về extensibility nhưng API verbose hơn, không cần cho scope này.
- `showdown`: Lớn hơn, ít maintained hơn.

### D2: Sanitize — DOMPurify
**Chọn**: `DOMPurify` (CDN, ~25kB gzip).  
**Lý do**: LLM output có thể chứa script injection nếu context bị poisoned. DOMPurify là tiêu chuẩn công nghiệp cho browser-side HTML sanitization. Không dùng: `sanitize-html` (Node.js only), trusted-types API (too verbose).

### D3: Syntax highlight — highlight.js (autodetect)
**Chọn**: `highlight.js` với autodetection, theme `github` light.  
**Lý do**: highlight.js hỗ trợ autodetect ngôn ngữ khi không có lang hint. Tích hợp tự nhiên với marked.js qua custom `renderer.code`. Theme `github` nhất quán với thiết kế hiện tại (light mode, accent xanh).

### D4: Chiến lược streaming — render sau khi done
**Chọn**: Trong khi stream, gom token vào biến `rawText`. Khi nhận event `done`, gọi `renderMarkdown(rawText)` và thay thế nội dung `textSpan`.  
**Lý do**: Render markdown từng token sẽ gây flicker do partial markdown (ví dụ `**bold` chưa đóng). Giải pháp "incremental render" phức tạp hơn và ít cải thiện UX đáng kể. Trade-off: text xuất hiện plain trong khi stream, đổi thành rendered khi done — acceptable vì stream thường nhanh.  
**Thay thế đã cân nhắc**: Render mỗi ~100ms (debounced) — phức tạp hơn, lợi ích nhỏ.

### D5: CSS scope — class `.md-content`
**Chọn**: Wrap nội dung rendered trong `<div class="md-content">`, style tất cả markdown elements trong scope đó.  
**Lý do**: Tránh style leak ra ngoài bubble. CSS selector ``.md-content h1 { }`` thay vì `h1 { }` toàn trang.

## Component Design

```
appendAssistantBubble()
  └─ bubble <div.msg-bubble>
       ├─ tool disclosures (unchanged)
       ├─ mdContainer <div.md-content>   ← NEW: chứa rendered HTML
       │    (thay thế textSpan)
       └─ typingEl <div.typing-indicator>

renderMarkdown(rawText) → sanitized HTML string
  1. marked.parse(rawText, { gfm: true, breaks: true })
  2. DOMPurify.sanitize(html, { USE_PROFILES: { html: true } })
  3. Return sanitized HTML

highlight.js integration:
  marked.setOptions({
    highlight: (code, lang) => hljs.highlightAuto(code, lang ? [lang] : undefined).value
  })
```

## File Changes

| File | Thay đổi |
|---|---|
| `static/index.html` | Thêm 3 CDN script tags (marked, DOMPurify, hljs) + hljs CSS |
| `static/app.js` | `appendAssistantBubble`: dùng `mdContainer` thay `textSpan`; thêm `renderMarkdown()`; cập nhật streaming handler và `renderMessages` |
| `static/style.css` | Thêm styles cho `.md-content` và các phần tử con |

## Risks / Trade-offs

| Rủi ro | Mức độ | Giảm thiểu |
|---|---|---|
| CDN không khả dụng (offline dev) | Thấp | Fallback graceful: nếu `marked` undefined, dùng textContent. Hoặc vendor thư viện vào `static/`. |
| highlight.js autodetect sai ngôn ngữ | Thấp | Acceptacle — autodetect đúng trong >80% trường hợp. User không thấy diff lớn. |
| Rendering chậm với response rất dài | Thấp | marked.parse là synchronous, ~1ms cho 10KB text. |
| LLM trả về HTML thô (không markdown) | Thấp | DOMPurify sanitize vẫn đảm bảo an toàn; nội dung sẽ render nhưng safe. |
