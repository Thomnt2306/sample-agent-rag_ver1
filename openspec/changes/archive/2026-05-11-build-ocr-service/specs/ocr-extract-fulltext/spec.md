## ADDED Requirements

### Requirement: Full-text extraction endpoint
The system SHALL provide a `POST /extract` endpoint that accepts a PDF or image file upload and returns the complete extracted text content along with an overall confidence score.

#### Scenario: Extract text from PDF file
- **WHEN** a client sends a `POST /extract` request with a valid PDF file (multipart/form-data)
- **THEN** the system SHALL convert each page to an image, run OCR on all pages, concatenate text by page order, and return a JSON response with fields: `text` (full extracted text), `confidence` (average score 0.0–1.0), `page_count` (number of pages processed), `pages` (array of per-page results with `page_num`, `text`, `confidence`)

#### Scenario: Extract text from image file
- **WHEN** a client sends a `POST /extract` request with a JPEG or PNG image file
- **THEN** the system SHALL run OCR directly on the image and return a JSON response with `text`, `confidence`, `page_count: 1`, and `pages` array with one entry

#### Scenario: Reject unsupported file type
- **WHEN** a client uploads a file with extension other than `.pdf`, `.jpg`, `.jpeg`, `.png`
- **THEN** the system SHALL return HTTP 422 with an error message describing supported formats

#### Scenario: Handle empty or unreadable file
- **WHEN** a client uploads a file that is empty or corrupted and cannot be processed
- **THEN** the system SHALL return HTTP 400 with an error message; it MUST NOT return HTTP 500

### Requirement: DPI override for PDF conversion
The system SHALL accept an optional `dpi` query parameter on `POST /extract` to control PDF-to-image conversion resolution.

#### Scenario: Use default DPI
- **WHEN** a client calls `POST /extract` without the `dpi` parameter
- **THEN** the system SHALL use 200 DPI as the default conversion resolution

#### Scenario: Use custom DPI
- **WHEN** a client calls `POST /extract?dpi=300`
- **THEN** the system SHALL use 300 DPI for PDF-to-image conversion

### Requirement: Confidence threshold filtering
The system SHALL accept an optional `confidence_threshold` query parameter (0.0–1.0) to filter out low-confidence OCR results.

#### Scenario: Filter low confidence lines
- **WHEN** a client calls `POST /extract?confidence_threshold=0.7`
- **THEN** the system SHALL exclude any detected text lines with confidence score below 0.7 from the returned `text` field; excluded lines count SHALL be reported in the response as `filtered_count`
