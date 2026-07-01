## ADDED Requirements

### Requirement: PDF documents rendered in-browser using pdf.js
The View page SHALL render PDF documents using the pdf.js library loaded from CDN, replacing the native browser `<iframe>` PDF renderer.

#### Scenario: PDF document renders in viewer
- **WHEN** the View page is opened for a document with `mime_type: "application/pdf"`
- **THEN** pdf.js loads the file from `/api/documents/{id}/file` and renders all pages as canvas elements stacked vertically inside the `#pdf-viewer` container

#### Scenario: Non-PDF document still shows as image
- **WHEN** the View page is opened for a document with an image MIME type (`image/jpeg`, `image/png`)
- **THEN** an `<img>` element is shown instead of the pdf.js viewer

#### Scenario: PDF viewer shows error if file unavailable
- **WHEN** pdf.js encounters an error loading the PDF (e.g., network error)
- **THEN** the `#pdf-viewer` container displays an error message instead of crashing silently

#### Scenario: PDF viewer provides download fallback link
- **WHEN** the View page is open for a PDF document
- **THEN** a download link pointing to `/api/documents/{id}/file` is visible below the viewer so the user can always retrieve the raw file
