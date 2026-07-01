## Why

The current DMS Engine uses minimal API pattern and ASP.NET Razor Pages which limits scalability for enterprise growth and has UX issues: the View Document page uses `<meta http-equiv="refresh">` to poll OCR status (causing full page reloads and poor UX), and serves PDF files as raw byte streams without a proper viewer experience.

## What Changes

- **BREAKING**: Replace minimal API (`DocumentsApi.cs` extension methods on `WebApplication`) with ASP.NET Core Web API controllers using `[ApiController]` and `[Route]` attributes
- **BREAKING**: Remove `MapDocumentsApi()` extension method; introduce `DocumentsController` in a new `Controllers/` folder
- Add `AddControllers()` and `MapControllers()` to `Program.cs`; remove minimal API route registrations
- Refactor `View.cshtml` to embed **pdf.js** for in-browser PDF rendering instead of raw `<iframe src=...>`
- Replace `<meta http-equiv="refresh" content="3">` on the View page with **AJAX polling** that updates OCR status and extracted text without full page reloads
- Keep Razor Pages for UI (Index, View pages) — only the API layer moves to controllers

## Capabilities

### New Capabilities

- `api-controllers`: REST API endpoints implemented as `DocumentsController` (`[ApiController]`) replacing the minimal API extension methods — same routes, same request/response contracts
- `pdf-js-viewer`: In-browser PDF rendering on the View page using pdf.js CDN, replacing the raw iframe approach
- `ajax-ocr-polling`: Client-side AJAX polling on the View page that refreshes status/confidence/extracted-text/entities sections without a full page reload

### Modified Capabilities

- (none — no existing OpenSpecs spec files cover these areas)

## Impact

- `src/dms-engine/Api/DocumentsApi.cs` — **removed** (replaced by `Controllers/DocumentsController.cs`)
- `src/dms-engine/Program.cs` — updated service registrations and route mappings
- `src/dms-engine/Pages/View.cshtml` — significant UI refactor (pdf.js + AJAX polling)
- `src/dms-engine/Pages/View.cshtml.cs` — minor: keep `OnGet` but also expose a lightweight status endpoint via the new API controller
- No changes to `domain.py`, MCP layer, or database schema
