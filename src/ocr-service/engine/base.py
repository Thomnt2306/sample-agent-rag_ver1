from __future__ import annotations

from abc import ABC, abstractmethod
from dataclasses import dataclass, field


@dataclass
class OCRLine:
    """A single detected text line with its confidence score."""

    text: str
    confidence: float


@dataclass
class OCRResult:
    """OCR output for a single image (page)."""

    lines: list[OCRLine] = field(default_factory=list)
    page_index: int = 0

    @property
    def full_text(self) -> str:
        """All accepted lines joined by newline."""
        return "\n".join(line.text for line in self.lines)

    @property
    def average_confidence(self) -> float:
        """Mean confidence across all lines; 0.0 if no lines."""
        if not self.lines:
            return 0.0
        return sum(line.confidence for line in self.lines) / len(self.lines)


class OCREngine(ABC):
    """Abstract base class that all OCR backend implementations must inherit."""

    @abstractmethod
    def extract(self, image_path: str) -> OCRResult:
        """Run OCR on a single image file.

        Args:
            image_path: Absolute path to a PNG/JPEG image file.

        Returns:
            OCRResult containing detected text lines and confidence scores.
        """
        raise NotImplementedError

    @property
    def engine_name(self) -> str:
        """Human-readable name for this engine."""
        return self.__class__.__name__
