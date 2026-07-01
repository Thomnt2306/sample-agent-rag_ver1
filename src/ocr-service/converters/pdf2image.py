#!/usr/bin/env python3
"""
converters/pdf2image.py — Convert PDF pages to PNG images using PyMuPDF.

Standalone module with no dependency on other ocr-service modules.
Can be used as a library or run as a CLI script.

Usage as library:
    from converters.pdf2image import convert_pdf
    image_paths = convert_pdf("input.pdf", output_dir="/tmp/pages", dpi=200)

Usage as CLI:
    python -m converters.pdf2image input.pdf --output-dir ./out --dpi 200
"""

from __future__ import annotations

import argparse
import sys
from pathlib import Path


def convert_pdf(pdf_path: str, output_dir: str, dpi: int = 200) -> list[str]:
    """Convert each page of a PDF to a PNG image file.

    Args:
        pdf_path: Absolute or relative path to the input PDF file.
        output_dir: Directory where output PNG images will be saved.
                    Created if it does not exist.
        dpi: Resolution for rendering. Default 200.

    Returns:
        List of absolute paths to the generated PNG files, ordered by page.

    Raises:
        ValueError: If the file does not exist or cannot be opened as a PDF.
    """
    import fitz  # PyMuPDF — imported here so the module is importable even without fitz

    pdf_file = Path(pdf_path)
    if not pdf_file.exists():
        raise ValueError(f"PDF file not found: {pdf_path}")

    out_dir = Path(output_dir)
    out_dir.mkdir(parents=True, exist_ok=True)

    try:
        doc = fitz.open(str(pdf_file))
    except Exception as exc:
        raise ValueError(f"Cannot open '{pdf_path}' as a PDF: {exc}") from exc

    if doc.page_count == 0:
        doc.close()
        raise ValueError(f"PDF has no pages: {pdf_path}")

    zoom = dpi / 72.0
    mat = fitz.Matrix(zoom, zoom)

    image_paths: list[str] = []
    try:
        for page_index in range(doc.page_count):
            page = doc[page_index]
            pix = page.get_pixmap(matrix=mat, alpha=False)
            img_path = out_dir / f"page_{page_index + 1:03d}.png"
            pix.save(str(img_path))
            image_paths.append(str(img_path.resolve()))
    finally:
        doc.close()

    return image_paths


def _build_cli_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        prog="python -m converters.pdf2image",
        description="Convert a PDF file to PNG images (one per page).",
    )
    parser.add_argument("pdf_path", help="Path to the input PDF file")
    parser.add_argument(
        "--output-dir",
        "-o",
        default=None,
        help="Output directory for PNG files (default: <pdf_stem>_images/ next to the PDF)",
    )
    parser.add_argument(
        "--dpi",
        "-d",
        type=int,
        default=200,
        help="Rendering resolution in DPI (default: 200)",
    )
    return parser


if __name__ == "__main__":
    parser = _build_cli_parser()
    args = parser.parse_args()

    pdf_file = Path(args.pdf_path)
    if not pdf_file.exists():
        print(f"Error: file not found: {args.pdf_path}", file=sys.stderr)
        sys.exit(1)

    output_dir = args.output_dir or str(pdf_file.parent / f"{pdf_file.stem}_images")

    try:
        paths = convert_pdf(args.pdf_path, output_dir, dpi=args.dpi)
    except ValueError as exc:
        print(f"Error: {exc}", file=sys.stderr)
        sys.exit(1)

    for p in paths:
        print(p)
