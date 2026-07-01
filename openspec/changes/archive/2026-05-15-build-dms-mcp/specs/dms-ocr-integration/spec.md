## MODIFIED Requirements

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
