from __future__ import annotations

from engine.base import OCREngine, OCRLine, OCRResult

_engine_instance: OCREngine | None = None


def get_engine() -> OCREngine:
    """Return the singleton OCR engine instance, creating it if needed.

    The engine type is determined by the OCR_ENGINE environment variable
    (via config.py). Defaults to PaddleOCR.
    """
    global _engine_instance
    if _engine_instance is None:
        _engine_instance = _create_engine()
    return _engine_instance


def _create_engine() -> OCREngine:
    import config

    engine_name = config.OCR_ENGINE.lower().strip()

    if engine_name == "paddle":
        from engine.paddle_engine import PaddleOCREngine
        return PaddleOCREngine()

    if engine_name == "trocr":
        from engine.trocr_engine import TrOCREngine
        return TrOCREngine()

    raise ValueError(
        f"Unknown OCR engine: '{engine_name}'. "
        "Supported values: 'paddle', 'trocr'. Set via OCR_ENGINE env var."
    )


__all__ = ["get_engine", "OCREngine", "OCRLine", "OCRResult"]
