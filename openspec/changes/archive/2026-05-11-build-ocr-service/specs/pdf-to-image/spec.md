## ADDED Requirements

### Requirement: PDF to image conversion module
The system SHALL provide a standalone `pdf2image` module at `src/ocr-service/converters/pdf2image.py` that converts a PDF file into a list of PNG image files using PyMuPDF (fitz), without requiring Poppler or other external system binaries.

#### Scenario: Convert single-page PDF
- **WHEN** `convert_pdf(pdf_path, output_dir, dpi=200)` is called with a valid single-page PDF
- **THEN** the function SHALL return a list containing exactly one file path pointing to a PNG image saved in `output_dir`

#### Scenario: Convert multi-page PDF
- **WHEN** `convert_pdf(pdf_path, output_dir, dpi=200)` is called with a PDF containing N pages
- **THEN** the function SHALL return a list of N file paths, one per page, named `page_001.png`, `page_002.png`, ..., `page_NNN.png` in order

#### Scenario: Custom DPI
- **WHEN** `convert_pdf` is called with `dpi=300`
- **THEN** each output image SHALL be rendered at 300 DPI resolution

#### Scenario: Invalid PDF path
- **WHEN** `convert_pdf` is called with a path that does not exist or is not a valid PDF
- **THEN** the function SHALL raise a `ValueError` with a descriptive message; it MUST NOT silently return an empty list

### Requirement: Standalone CLI usage
The `pdf2image` module SHALL be executable as a standalone CLI script via `python -m converters.pdf2image <pdf_path> [--output-dir <dir>] [--dpi <dpi>]`.

#### Scenario: CLI converts PDF and prints output paths
- **WHEN** the user runs `python -m converters.pdf2image input.pdf --output-dir ./out --dpi 200`
- **THEN** the script SHALL convert the PDF, print each output image path to stdout (one per line), and exit with code 0

#### Scenario: CLI error on missing input file
- **WHEN** the user provides a non-existent PDF path
- **THEN** the script SHALL print an error message to stderr and exit with code 1

### Requirement: Module importability by other services
The `pdf2image` module SHALL be importable as a library from other Python services in the project without depending on the OCR service's other modules.

#### Scenario: Import from another service
- **WHEN** another Python module executes `from converters.pdf2image import convert_pdf`
- **THEN** the import SHALL succeed without requiring `paddleocr`, `fastapi`, or any other OCR-service-specific dependency
