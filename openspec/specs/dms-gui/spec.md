# dms-gui Specification

## Purpose
TBD - created by archiving change build-dms-engine. Update Purpose after archive.
## Requirements
### Requirement: Document list page
The system SHALL serve a web GUI at `GET /` displaying a list of all documents in a table with columns: filename, doc_type, status (colored badge), confidence score, uploaded date. Each row SHALL have a "View" link to the split-pane viewer.

#### Scenario: List page loads with documents
- **WHEN** a user navigates to `GET /` in a browser
- **THEN** the page renders an HTML table with one row per document showing filename, status badge, and confidence

#### Scenario: List page shows empty state
- **WHEN** no documents exist
- **THEN** the page renders an empty state message: "No documents yet. Upload one to get started."

#### Scenario: Upload form on list page
- **WHEN** a user selects a file in the upload form and clicks Upload
- **THEN** the browser submits a `POST /api/documents` request and the page refreshes showing the new pending document

---

### Requirement: Split-pane document viewer
The system SHALL serve a split-pane viewer at `GET /view/:id` with:
- **Left pane:** Renders the document — PDF files using PDF.js embedded viewer; image files using a native `<img>` tag
- **Right pane:** Displays document metadata (id, filename, doc_type, status badge, confidence score, created_at, updated_at), entities (formatted JSON table), and full extracted text in a scrollable pre-formatted block

#### Scenario: PDF document viewed
- **WHEN** a user navigates to `/view/:id` for a PDF document
- **THEN** the left pane renders the PDF using PDF.js with navigation controls; the right pane shows metadata and extracted text

#### Scenario: Image document viewed
- **WHEN** a user navigates to `/view/:id` for a JPEG or PNG document
- **THEN** the left pane shows the image scaled to fit; the right pane shows metadata and extracted text

#### Scenario: Document with pending/processing status viewed
- **WHEN** a user navigates to `/view/:id` for a document with `status: "pending"` or `"processing"`
- **THEN** the right pane shows a status indicator with a note that OCR is in progress; page auto-refreshes every 3 seconds until status changes

#### Scenario: Unknown document ID
- **WHEN** a user navigates to `/view/:id` with a non-existent ID
- **THEN** the server returns HTTP 404 with an error page

---

### Requirement: Status badge color coding
Status badges in the GUI SHALL use consistent color coding to aid demo readability.

#### Scenario: Status badge colors
- **WHEN** a document status is rendered in the GUI
- **THEN** `completed` → green badge, `needs_review` → yellow badge, `failed` → red badge, `processing` → blue badge, `pending` → gray badge

