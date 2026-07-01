## ADDED Requirements

### Requirement: Abstract OCR engine interface
The system SHALL define an abstract base class `OCREngine` in `src/ocr-service/engine/base.py` that all backend OCR implementations MUST inherit from. The interface SHALL define a standardized `OCRResult` data structure and a single `extract` method.

#### Scenario: OCRResult structure
- **WHEN** any OCR engine returns a result
- **THEN** it SHALL return an `OCRResult` object with fields: `lines` (list of `OCRLine` objects each having `text: str` and `confidence: float`), `page_index` (int, 0-based), and a computed property `full_text` (all lines joined by newline) and `average_confidence` (mean of all line confidence scores, or 0.0 if no lines)

#### Scenario: Engine extract method signature
- **WHEN** any class implementing `OCREngine` is instantiated
- **THEN** it SHALL expose method `extract(image_path: str) -> OCRResult` and raise `NotImplementedError` if the base class method is called directly

### Requirement: PaddleOCR engine implementation
The system SHALL provide a `PaddleOCREngine` class in `src/ocr-service/engine/paddle_engine.py` implementing the `OCREngine` interface using PP-OCRv5 mobile models for Vietnamese text recognition.

#### Scenario: Engine initializes once at service startup
- **WHEN** the OCR service application starts
- **THEN** `PaddleOCREngine` SHALL be instantiated exactly once and reused across all requests (singleton pattern); PaddleOCR model loading SHALL NOT happen per-request

#### Scenario: Extract text from image
- **WHEN** `PaddleOCREngine.extract(image_path)` is called with a valid image path
- **THEN** it SHALL return an `OCRResult` with all detected text lines and their confidence scores from PaddleOCR's `predict()` output

#### Scenario: Handle image with no detectable text
- **WHEN** `PaddleOCREngine.extract` is called on an image with no readable text
- **THEN** it SHALL return an `OCRResult` with an empty `lines` list (not raise an exception)

### Requirement: Engine selection via configuration
The system SHALL select the active OCR engine based on the environment variable `OCR_ENGINE` at startup time.

#### Scenario: Default to PaddleOCR
- **WHEN** `OCR_ENGINE` environment variable is not set
- **THEN** the system SHALL use `PaddleOCREngine` as the active engine

#### Scenario: Select engine by name
- **WHEN** `OCR_ENGINE=paddle` is set
- **THEN** the system SHALL instantiate `PaddleOCREngine`
- **WHEN** `OCR_ENGINE=trocr` is set
- **THEN** the system SHALL instantiate `TrOCREngine` (or raise `NotImplementedError` if not yet implemented, with a clear error message at startup)

### Requirement: TrOCR engine stub
The system SHALL provide a `TrOCREngine` class in `src/ocr-service/engine/trocr_engine.py` implementing the `OCREngine` interface as a placeholder for future implementation.

#### Scenario: TrOCR engine raises NotImplementedError
- **WHEN** `TrOCREngine.extract()` is called
- **THEN** it SHALL raise `NotImplementedError` with the message `"TrOCR engine not yet implemented. Set OCR_ENGINE=paddle to use PaddleOCR."`

### Requirement: Health check endpoint
The system SHALL provide a `GET /health` endpoint that returns service status and the active engine name.

#### Scenario: Health check returns OK
- **WHEN** a client calls `GET /health`
- **THEN** the system SHALL return HTTP 200 with JSON: `{"status": "ok", "engine": "<active_engine_name>", "version": "<service_version>"}`
