## Tasks

### T1 — Thêm thư viện CDN vào `index.html`
- Thêm `<link>` cho highlight.js CSS theme (github) vào `<head>`
- Thêm `<script>` cho `marked.js`, `DOMPurify`, `highlight.js` trước `app.js`
- Verify thứ tự load đúng (hljs trước marked để integration hoạt động)

### T2 — Cấu hình marked.js với highlight.js trong `app.js`
- Thêm block khởi tạo ở đầu file: set `marked` options với custom `renderer.code` gọi `hljs`
- Thêm hàm `renderMarkdown(rawText)`: `marked.parse()` → `DOMPurify.sanitize()` → return HTML string
- Handle trường hợp `marked` hoặc `DOMPurify` chưa load (fallback graceful)

### T3 — Cập nhật `appendAssistantBubble` trong `app.js`
- Thay `textSpan` (`<span>`) bằng `mdContainer` (`<div class="md-content">`)
- Hàm vẫn trả về `{ row, bubble, mdContainer, typingEl }` để caller cập nhật
- Khi có `text` truyền vào (load history): gọi `renderMarkdown(text)` và set `innerHTML`

### T4 — Cập nhật streaming handler trong `app.js`
- Khai báo biến `rawText = ''` trước vòng lặp stream
- Event `token`: `rawText += event.content` và hiển thị raw text tạm thời bằng `textContent` (để user thấy text đang stream)
- Event `done`: gọi `mdContainer.innerHTML = renderMarkdown(rawText)` để replace bằng rendered HTML

### T5 — Cập nhật `renderMessages` trong `app.js`
- Trong `appendAssistantBubble(msg.content, ...)`: đảm bảo hàm đã cập nhật render markdown từ `msg.content`
- Không cần thay đổi gọi hàm — T3 đã xử lý render khi `text` được truyền vào

### T6 — Thêm CSS cho `.md-content` vào `style.css`
- Reset: `line-height`, `font-size` kế thừa từ bubble
- Headings `h1–h3`: font-weight, margin-top/bottom, border-bottom cho h1/h2
- Lists `ul/ol`: padding-left, list-style, `li` margin
- Inline code `code`: background, padding, border-radius, font-family monospace
- Code blocks `pre code`: display block, overflow-x auto, padding, border-radius, background
- Blockquote: border-left, padding-left, color muted
- Tables: border-collapse, full width, `th/td` padding + border
- Paragraphs: margin-bottom (trừ `p:last-child`)
- Links: color accent, no text-decoration, hover underline

### T7 — Kiểm tra và điều chỉnh
- Chạy chatbot, test prompt có markdown: `"Liệt kê các bước cài đặt"`, `"Viết code Python hello world"`, bảng so sánh
- Verify streaming hiển thị plain text → chuyển rendered khi done
- Verify load history hiển thị markdown đúng
- Verify không có XSS (test với prompt chứa `<script>alert(1)</script>`)
- Kiểm tra mobile viewport (responsive)
