## 1. Project Setup

- [x] 1.1 Add `AddControllers()` and `AddEndpointsApiExplorer()` to `Program.cs` service registrations
- [x] 1.2 Replace `app.MapDocumentsApi()` with `app.MapControllers()` in `Program.cs`
- [x] 1.3 Remove the `app.MapFallback` 404 handler that conflicts with controller routing (or keep it scoped to non-API routes)

## 2. API Controllers

- [x] 2.1 Create `Controllers/` directory and `Controllers/DocumentsController.cs` with `[ApiController]`, `[Route("api/documents")]`
- [x] 2.2 Implement `GET /health` as a separate `HealthController` or inline action
- [x] 2.3 Migrate `GET /api/documents` (list with filters) to controller action
- [x] 2.4 Migrate `GET /api/documents/search` to controller action (must be registered before `{id}` route)
- [x] 2.5 Migrate `GET /api/documents/{id}` to controller action
- [x] 2.6 Migrate `POST /api/documents` (upload + fire-and-forget OCR) to controller action; use `IServiceScopeFactory` for OCR background task scope
- [x] 2.7 Migrate `PATCH /api/documents/{id}` to controller action
- [x] 2.8 Migrate `DELETE /api/documents/{id}` to controller action
- [x] 2.9 Migrate `GET /api/documents/{id}/file` to controller action (file download)
- [x] 2.10 Delete `Api/DocumentsApi.cs`

## 3. PDF.js Viewer

- [x] 3.1 Add pdf.js CDN script tags to `Pages/Shared/_Layout.cshtml` or directly in `View.cshtml` (page-level)
- [x] 3.2 Replace `<iframe src="/api/documents/{id}/file">` in `View.cshtml` with a `<div id="pdf-viewer">` container for PDF documents
- [x] 3.3 Write JavaScript in `View.cshtml` to initialise pdf.js, load the PDF from `/api/documents/{id}/file`, and render all pages as `<canvas>` elements inside `#pdf-viewer`
- [x] 3.4 Add error handling in the pdf.js init script — show a message in `#pdf-viewer` if loading fails
- [x] 3.5 Add a download fallback link below the pdf.js viewer pointing to `/api/documents/{id}/file`

## 4. AJAX OCR Polling

- [x] 4.1 Remove `<meta http-equiv="refresh" content="3">` from `View.cshtml`
- [x] 4.2 Add `id` attributes to the DOM elements that need in-place updates: status badge, confidence cell, extracted text container, entities container, processing notice banner
- [x] 4.3 Write JavaScript `setInterval` polling block in `View.cshtml` that starts only when initial status is `pending` or `processing`
- [x] 4.4 On each poll response, update status badge, confidence, extracted text, and entities DOM elements
- [x] 4.5 Clear the interval and hide the processing notice when status leaves `pending`/`processing`

## 5. Build & Verification

- [x] 5.1 Run `dotnet build` — zero errors, zero warnings
- [ ] 5.2 Start the app with `dotnet run` and verify all API endpoints respond correctly via a browser or curl
- [ ] 5.3 Upload a PDF document via the UI and confirm pdf.js renders it
- [ ] 5.4 Upload a document and observe AJAX polling updating the status badge without a full page reload
