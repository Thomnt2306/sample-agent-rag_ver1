# dms-ocr-integration Specification

## Purpose
TBD - created by archiving change build-dms-engine. Update Purpose after archive.
## Requirements
### Requirement: Auto-trigger OCR on upload
After a document is successfully stored, the system SHALL automatically call the OCR engine's `POST /extract` endpoint in the background (non-blocking). The document `status` SHALL be set to `processing` during the call.

#### Scenario: OCR triggered after upload
- **WHEN** a document is uploaded and stored with `status: "pending"`
- **THEN** the system transitions `status` to `"processing"` and initiates an HTTP POST to `${OCR_ENGINE_URL}/extract` with the document file

#### Scenario: OCR call does not block upload response
- **WHEN** a client uploads a document
- **THEN** the upload API responds with HTTP 201 before OCR processing completes

---

### Requirement: Apply confidence thresholds to OCR result
After receiving the OCR response, the system SHALL update the document record with `extracted_text` and `confidence`. Regardless of the confidence score, if OCR processing succeeds (2xx response from OCR engine), the document status SHALL be set to `needs_review`. The `confidence` value SHALL be stored for agent reference but SHALL NOT determine the document status.

Only if OCR processing fails (engine unreachable, non-2xx response, or parse error) SHALL the status be set to `failed`.

#### Scenario: High confidence result
- **WHEN** OCR returns `confidence >= 0.85`
- **THEN** document `status` is set to `"needs_review"` and `extracted_text` is stored

#### Scenario: Medium confidence result
- **WHEN** OCR returns `0.70 <= confidence < 0.85`
- **THEN** document `status` is set to `"needs_review"` and `extracted_text` is stored

#### Scenario: Low confidence result
- **WHEN** OCR returns `confidence < 0.70`
- **THEN** document `status` is set to `"needs_review"` and `extracted_text` is stored with the low-confidence result

#### Scenario: OCR engine returns error
- **WHEN** the OCR engine responds with a non-2xx status code or is unreachable
- **THEN** document `status` is set to `"failed"` and `metadata.ocr_error` contains the error reason

---

### Requirement: Handle OCR engine unavailability
If the OCR engine is unreachable or returns an error, the document `status` SHALL be set to `"failed"` and an error message SHALL be stored in `metadata.ocr_error`. The document record SHALL remain accessible.

#### Scenario: OCR engine unreachable
- **WHEN** the HTTP call to `ocr-engine` fails with a connection error
- **THEN** document `status` is set to `"failed"` and `metadata.ocr_error` contains the error reason

#### Scenario: OCR engine returns 4xx/5xx
- **WHEN** the OCR engine responds with a non-2xx status code
- **THEN** document `status` is set to `"failed"` and `metadata.ocr_error` contains the response status and body

---

### Requirement: OCR engine URL configurable
The OCR engine base URL SHALL be configurable via the `OCR_ENGINE_URL` environment variable, defaulting to `http://ocr-engine:8000`.

#### Scenario: Custom OCR URL via env var
- **WHEN** `OCR_ENGINE_URL=http://localhost:8001` is set
- **THEN** the system calls `http://localhost:8001/extract` for OCR requests

#### Scenario: Default URL used when env var absent
- **WHEN** `OCR_ENGINE_URL` is not set
- **THEN** the system uses `http://ocr-engine:8000` as the OCR endpoint

