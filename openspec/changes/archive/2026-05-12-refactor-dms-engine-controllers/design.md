## Context

The DMS Engine (`src/dms-engine/`) is an ASP.NET Core 9 web application that provides:
- A REST API for document management (upload, list, get, patch, delete, download)
- A Razor Pages UI for browsing and viewing documents

**Current state issues:**

1. **Minimal API** — All REST endpoints are registered via a static extension method `DocumentsApi.MapDocumentsApi()` using `app.MapGet/MapPost/...`. This pattern is good for small apps but makes it difficult to add cross-cutting concerns (authorization, versioning, action filters) and grows unwieldy as the API surface expands.

2. **PDF preview** — The View page renders PDFs using `<iframe src="/api/documents/{id}/file">`. This relies entirely on the browser's built-in PDF renderer, which is inconsistent across browsers and provides no zoom controls, text selection, or page navigation API hooks.

3. **OCR status polling** — The View page adds `<meta http-equiv="refresh" content="3">` while OCR is running. This causes a full HTML page reload every 3 seconds, losing scroll position, flickering the UI, and re-downloading all assets.

---

## Goals / Non-Goals

**Goals:**

- Replace minimal API extension methods with a proper `[ApiController]` class (`DocumentsController`) with the same routes and response contracts
- Add `pdf.js` (CDN) as the PDF rendering engine on the View page; remove the raw `<iframe>` for PDFs
- Replace `<meta http-equiv="refresh">` OCR polling with client-side AJAX `setInterval` that fetches `/api/documents/{id}` and updates DOM in-place
- Keep Razor Pages for the UI layer (no SPA migration)
- Maintain full backward compatibility on all API routes and response shapes

**Non-Goals:**

- Adding new REST endpoints or changing existing request/response schemas
- Migrating the OCR engine or service layer
- Adding authentication / authorization
- Adding API versioning
- Changing the database schema or `DocumentRepository`

---

## Decisions

### D1: ASP.NET Core Web API Controllers over Minimal API

**Decision:** Move all API endpoints from `DocumentsApi.cs` (minimal API extension) into `Controllers/DocumentsController.cs` using `[ApiController]`, `[Route("api/documents")]`, and HTTP method attributes.

**Rationale:**
- Controllers support `[Authorize]`, `[ActionFilter]`, `IActionResult` return types, model binding, and `ModelState` validation — all critical for future enterprise features.
- Controller classes are first-class DI citizens: dependencies injected via constructor, no need for route-level parameter injection.
- Easier to unit test in isolation (instantiate controller, call method, assert `IActionResult`).

**Alternative considered:** Keep minimal API but add filter middleware. Rejected — this is a workaround, not a structural fix, and adds implicit ordering complexity.

### D2: pdf.js CDN for PDF Rendering

**Decision:** On `View.cshtml`, replace `<iframe src="/api/documents/{id}/file">` for PDF files with a `<div id="pdf-viewer">` and initialize pdf.js from the Mozilla CDN (`https://cdnjs.cloudflare.com/ajax/libs/pdf.js/`).

**Rationale:**
- pdf.js renders each PDF page to a `<canvas>`, giving full control over zoom, page navigation, and accessibility.
- CDN delivery avoids adding binary assets to the repo.
- Graceful fallback: if pdf.js fails to load (offline), the viewer div shows an error message; the file is still downloadable via the existing `/api/documents/{id}/file` endpoint.

**Alternative considered:** Embed pdf.js as a static asset bundled with the project. Deferred — for a POC this adds build complexity. Can revisit when bundling is added.

### D3: AJAX Polling via `setInterval` + `fetch`

**Decision:** On `View.cshtml`, replace `<meta http-equiv="refresh">` with a `<script>` block that:
1. Detects initial OCR status (`pending` or `processing`) from the Razor model.
2. If in-progress, starts a `setInterval` at 3000 ms calling `fetch('/api/documents/{id}')`.
3. On each response, updates status badge, confidence, extracted text, and entities in-place.
4. Clears the interval once status is neither `pending` nor `processing`.

**Rationale:**
- No full page reload = no flicker, no scroll-position loss, no asset re-download.
- Uses the existing `GET /api/documents/{id}` endpoint — no new server code needed.
- Native `fetch` API requires no additional JS libraries.

**Alternative considered:** Server-Sent Events (SSE) or WebSockets for push-based updates. Rejected for now — adds server complexity and the current polling interval (3 s) is acceptable UX. Can upgrade later.

---

## Risks / Trade-offs

| Risk | Mitigation |
|---|---|
| Controller DI for `OcrService` is `Scoped` — fire-and-forget `Task.Run` inside a controller will outlive the request scope | Inject `IServiceScopeFactory` and create a new scope inside the task, same pattern already used |
| `PATCH` with raw `StreamReader` body parsing is fragile | Keep current `JsonDocument` parsing for now; can add model binding in a future refactor |
| pdf.js CDN requires outbound internet access in prod/air-gapped env | Document this; add a TODO comment to embed locally in future |
| AJAX polling exposes the `GET /api/documents/{id}` endpoint to slightly higher request volume | At POC scale this is negligible; rate-limit if productionised |

---

## Migration Plan

1. Add `AddControllers()` + `AddEndpointsApiExplorer()` to `Program.cs` service registrations.
2. Create `Controllers/DocumentsController.cs` — copy logic from `DocumentsApi.cs`, adapt to `IActionResult` returns.
3. Remove `app.MapDocumentsApi()` call; add `app.MapControllers()`.
4. Delete `Api/DocumentsApi.cs`.
5. Update `Pages/View.cshtml` — add pdf.js script tags and viewer container; remove iframe for PDFs.
6. Update `Pages/View.cshtml` — add AJAX polling script; remove `<meta http-equiv="refresh">`.
7. Build and smoke-test locally with `dotnet run`.

**Rollback:** Git revert. No database migrations involved.

---

## Open Questions

- Should the controller return `IActionResult` or typed `ActionResult<T>`? → Use `IActionResult` for now to match current minimal API `Results.*` style with minimum change.
- Should pdf.js page navigation controls be added, or just single-page render? → Render all pages stacked vertically (simplest approach that shows full document).
