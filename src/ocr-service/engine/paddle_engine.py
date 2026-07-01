from __future__ import annotations

from engine.base import OCREngine, OCRLine, OCRResult


class PaddleOCREngine(OCREngine):
    """OCR engine backed by PaddleOCR PP-OCRv5 mobile models (Vietnamese)."""

    def __init__(self) -> None:
        from paddleocr import PaddleOCR

        self._ocr = PaddleOCR(
            text_detection_model_name="PP-OCRv5_mobile_det",
            text_recognition_model_name="PP-OCRv5_mobile_rec",
            lang="vi",
            use_doc_orientation_classify=False,
            use_doc_unwarping=False,
            use_textline_orientation=True,
        )

    @property
    def engine_name(self) -> str:
        return "paddle"

    def extract(self, image_path: str) -> OCRResult:
        """Run PaddleOCR on a single image and return an OCRResult."""
        results = self._ocr.predict(image_path)

        lines: list[OCRLine] = []
        for res in results:
            texts = res.get("rec_texts", [])
            scores = res.get("rec_scores", [])
            for text, conf in zip(texts, scores):
                if text and text.strip():
                    lines.append(OCRLine(text=text.strip(), confidence=float(conf)))

        return OCRResult(lines=lines)
