from __future__ import annotations

import shutil
import tempfile
from pathlib import Path
from typing import Annotated

from fastapi import APIRouter, File, HTTPException, Query, UploadFile
from fastapi.responses import JSONResponse

import config
from converters.pdf2image import convert_pdf
from engine import get_engine
from extractors.admin_doc import extract_admin_metadata

router = APIRouter()

SUPPORTED_EXTENSIONS = {".pdf", ".jpg", ".jpeg", ".png"}


def _is_pdf(filename: str) -> bool:
    return Path(filename).suffix.lower() == ".pdf"


def _validate_extension(filename: str) -> None:
    ext = Path(filename).suffix.lower()
    if ext not in SUPPORTED_EXTENSIONS:
        raise HTTPException(
            status_code=422,
            detail=(
                f"Unsupported file type '{ext}'. "
                f"Supported: {', '.join(sorted(SUPPORTED_EXTENSIONS))}"
            ),
        )


async def _run_ocr(
    file: UploadFile,
    dpi: int,
    confidence_threshold: float,
) -> dict:
    """Core pipeline: save upload → convert PDF if needed → OCR each page → aggregate."""
    _validate_extension(file.filename or "")

    engine = get_engine()
    tmp_dir = tempfile.mkdtemp(prefix="ocr_svc_")

    try:
        # Save uploaded file to temp directory
        upload_path = Path(tmp_dir) / (file.filename or "upload")
        content = await file.read()
        if not content:
            raise HTTPException(status_code=400, detail="Uploaded file is empty.")
        upload_path.write_bytes(content)

        # Determine image paths to process
        if _is_pdf(file.filename or ""):
            images_dir = Path(tmp_dir) / "pages"
            images_dir.mkdir()
            try:
                image_paths = convert_pdf(str(upload_path), str(images_dir), dpi=dpi)
            except ValueError as exc:
                raise HTTPException(status_code=400, detail=str(exc))
        else:
            image_paths = [str(upload_path)]

        if not image_paths:
            raise HTTPException(status_code=400, detail="No pages could be extracted from the file.")

        # Run OCR on each image
        pages_output = []
        total_accepted = 0
        total_filtered = 0

        for idx, img_path in enumerate(image_paths):
            result = engine.extract(img_path)

            accepted_lines = [ln for ln in result.lines if ln.confidence >= confidence_threshold]
            filtered_count = len(result.lines) - len(accepted_lines)

            page_text = "\n".join(ln.text for ln in accepted_lines)
            page_conf = (
                sum(ln.confidence for ln in accepted_lines) / len(accepted_lines)
                if accepted_lines
                else 0.0
            )

            pages_output.append({
                "page_num": idx + 1,
                "text": page_text,
                "confidence": round(page_conf, 4),
                "line_count": len(accepted_lines),
            })
            total_accepted += len(accepted_lines)
            total_filtered += filtered_count

        full_text = "\n\n".join(p["text"] for p in pages_output)
        overall_conf = (
            sum(p["confidence"] * p["line_count"] for p in pages_output) / total_accepted
            if total_accepted > 0
            else 0.0
        )

        return {
            "text": full_text,
            "confidence": round(overall_conf, 4),
            "page_count": len(image_paths),
            "filtered_count": total_filtered,
            "pages": pages_output,
        }

    finally:
        shutil.rmtree(tmp_dir, ignore_errors=True)


@router.get("/health")
async def health() -> JSONResponse:
    """Service health check."""
    engine = get_engine()
    return JSONResponse({
        "status": "ok",
        "engine": engine.engine_name,
        "version": config.SERVICE_VERSION,
    })


@router.post("/extract")
async def extract_fulltext(
    file: Annotated[UploadFile, File(description="PDF or image file (PDF, JPEG, PNG)")],
    dpi: Annotated[int, Query(description="DPI for PDF-to-image conversion", ge=72, le=600)] = config.OCR_DPI,
    confidence_threshold: Annotated[
        float, Query(description="Minimum confidence threshold (0.0–1.0)", ge=0.0, le=1.0)
    ] = config.OCR_CONFIDENCE_THRESHOLD,
) -> JSONResponse:
    """Extract full text from a PDF or image file using OCR.

    Returns full text, overall confidence score, per-page breakdown,
    and count of lines filtered below the confidence threshold.
    """
    result = await _run_ocr(file, dpi=dpi, confidence_threshold=confidence_threshold)
    return JSONResponse(result)


@router.post("/extract-structured")
async def extract_structured(
    file: Annotated[UploadFile, File(description="PDF or image file of a Vietnamese administrative document")],
    dpi: Annotated[int, Query(description="DPI for PDF-to-image conversion", ge=72, le=600)] = config.OCR_DPI,
    confidence_threshold: Annotated[
        float, Query(description="Minimum confidence threshold (0.0–1.0)", ge=0.0, le=1.0)
    ] = config.OCR_CONFIDENCE_THRESHOLD,
) -> JSONResponse:
    """Extract full text AND structured metadata from a Vietnamese administrative document.

    Returns OCR text plus parsed fields: so_van_ban, ngay_ky, co_quan_ban_hanh,
    nguoi_ky, trich_yeu, loai_van_ban. Fields not found will be null.
    """
    ocr_result = await _run_ocr(file, dpi=dpi, confidence_threshold=confidence_threshold)
    metadata = extract_admin_metadata(ocr_result["text"])
    fields_found = sum(1 for v in metadata.values() if v is not None)

    return JSONResponse({
        "raw_text": ocr_result["text"],
        "confidence": ocr_result["confidence"],
        "page_count": ocr_result["page_count"],
        "metadata": metadata,
        "extraction_quality": {
            "fields_found": fields_found,
            "fields_total": len(metadata),
        },
    })
