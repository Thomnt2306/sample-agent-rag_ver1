from __future__ import annotations

from engine.base import OCREngine, OCRResult


class TrOCREngine(OCREngine):
    """Placeholder for Microsoft TrOCR engine (not yet implemented).

    To enable, install transformers + torch and implement this class.
    Switch to this engine by setting: OCR_ENGINE=trocr
    """

    @property
    def engine_name(self) -> str:
        return "trocr"

    def extract(self, image_path: str) -> OCRResult:
        raise NotImplementedError(
            "TrOCR engine not yet implemented. Set OCR_ENGINE=paddle to use PaddleOCR."
        )
