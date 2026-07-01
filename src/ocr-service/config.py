from __future__ import annotations

import os


OCR_ENGINE: str = os.getenv("OCR_ENGINE", "paddle") # trocr or paddle
OCR_DPI: int = int(os.getenv("OCR_DPI", "200"))
OCR_CONFIDENCE_THRESHOLD: float = float(os.getenv("OCR_CONFIDENCE_THRESHOLD", "0.5"))
SERVICE_VERSION: str = "0.1.0"
