## ADDED Requirements

### Requirement: OCR status updated via AJAX polling without full page reload
The View page SHALL poll the document status endpoint and update the UI in-place using JavaScript `fetch` and `setInterval`, replacing the `<meta http-equiv="refresh">` mechanism.

#### Scenario: Polling starts automatically when OCR is in progress
- **WHEN** the View page is loaded and the document status is `pending` or `processing`
- **THEN** a JavaScript interval starts polling `GET /api/documents/{id}` every 3 seconds

#### Scenario: Status badge updated without page reload
- **WHEN** the AJAX poll returns a response with a new `status` value
- **THEN** the status badge element in the DOM is updated in-place to reflect the new status

#### Scenario: Confidence value updated without page reload
- **WHEN** the AJAX poll returns a response with a `confidence` value
- **THEN** the confidence display in the metadata table is updated in-place

#### Scenario: Extracted text updated without page reload
- **WHEN** the AJAX poll returns a response with non-empty `extracted_text`
- **THEN** the extracted text section in the DOM is updated with the new content

#### Scenario: Entities section updated without page reload
- **WHEN** the AJAX poll returns a response with non-empty `entities`
- **THEN** the entities section in the DOM is shown and updated with the new JSON content

#### Scenario: Polling stops when OCR is complete
- **WHEN** the AJAX poll returns a `status` that is not `pending` or `processing` (e.g., `completed`, `needs_review`, `failed`)
- **THEN** the JavaScript interval is cleared and no further polling requests are made

#### Scenario: No polling when OCR is already finished
- **WHEN** the View page is loaded and the document status is already `completed`, `needs_review`, or `failed`
- **THEN** no polling interval is started
