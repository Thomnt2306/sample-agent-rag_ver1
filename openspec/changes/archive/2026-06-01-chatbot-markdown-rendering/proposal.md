## Why

Hiện tại chatbot hiển thị phản hồi của LLM dưới dạng **raw text** — các ký tự markdown như `**bold**`, `### heading`, `` `code` ``, danh sách `- item` đều xuất hiện nguyên xi. Điều này gây khó đọc, đặc biệt khi LLM trả về hướng dẫn, danh sách bước thực hiện, hay code snippet — những nội dung rất phổ biến trong ngữ cảnh DMS.

Người dùng nghiệp vụ kỳ vọng một giao diện trực quan: tiêu đề rõ ràng, danh sách bullet dễ đọc, code được highlight, bảng được render đúng.

## What Changes

- **`static/index.html`**: Thêm thư viện `marked.js`, `DOMPurify`, `highlight.js` từ CDN (không cần build step).
- **`static/app.js`**: Cập nhật hàm `appendAssistantBubble` và `renderMessages` để render markdown thành HTML thay vì plain text.
  - Trong **streaming**: gom token vào buffer text thô; render markdown sau khi stream `done`.
  - Trong **load history**: render markdown ngay khi hiển thị tin nhắn cũ.
- **`static/style.css`**: Thêm CSS cho các phần tử markdown bên trong bubble (`h1–h6`, `ul/ol`, `code`, `pre`, `table`, `blockquote`, `hr`).

## Capabilities

### New Capabilities

- `chatbot-markdown-render`: Chuyển đổi markdown response từ LLM sang HTML có định dạng với heading, list, inline code, code block (syntax highlight), bảng, và blockquote.
- `chatbot-markdown-sanitize`: Sanitize HTML output bằng DOMPurify trước khi inject vào DOM — ngăn XSS từ nội dung LLM.
- `chatbot-code-highlight`: Code blocks (```` ```lang ... ``` ````) được highlight syntax màu sắc bằng highlight.js.

### Modified Capabilities

- `chatbot-frontend-ui`: Assistant message bubbles chuyển từ plain text sang rendered HTML.

## Impact

- **Files thay đổi**: `static/index.html`, `static/app.js`, `static/style.css`
- **Dependencies mới**: `marked.js` ~15kB, `DOMPurify` ~25kB, `highlight.js` ~1MB (CDN, cached) — không thêm package Python.
- **Không thay đổi**: Backend FastAPI, agent core, session API, streaming protocol.
- **Breaking changes**: Không — đây là thay đổi thuần frontend rendering.
