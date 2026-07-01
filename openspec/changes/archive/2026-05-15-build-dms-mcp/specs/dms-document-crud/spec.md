## MODIFIED Requirements

### Requirement: Update document
The system SHALL allow partial updates to a document record via `PATCH /api/documents/:id`. Updatable fields: `doc_type`, `status`, `entities`, `metadata`, `extracted_text`. A special field `trigger_ocr: true` SHALL re-trigger OCR processing for the document.

#### Scenario: Update doc_type
- **WHEN** a client sends `PATCH /api/documents/:id` with `{"doc_type": "invoice"}`
- **THEN** the system returns HTTP 200 with the updated document record and updated `updated_at`

#### Scenario: Re-trigger OCR
- **WHEN** a client sends `PATCH /api/documents/:id` with `{"trigger_ocr": true}`
- **THEN** the system sets `status: "processing"`, initiates OCR call in background, returns HTTP 200

#### Scenario: Update non-existent document
- **WHEN** a client sends `PATCH /api/documents/:id` with a non-existent ID
- **THEN** the system returns HTTP 404

#### Scenario: Update extracted_text
- **WHEN** a client sends `PATCH /api/documents/:id` with `{"extracted_text": "<corrected content>"}`
- **THEN** the system updates `extracted_text` in the document record and returns HTTP 200 with the updated document

#### Scenario: Update extracted_text with null clears the field
- **WHEN** a client sends `PATCH /api/documents/:id` with `{"extracted_text": null}`
- **THEN** the system sets `extracted_text` to null and returns HTTP 200
