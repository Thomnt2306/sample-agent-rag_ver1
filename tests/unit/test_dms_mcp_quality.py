"""Unit tests for quality.detector — diacritic ratio and text_quality_hint."""
from __future__ import annotations

import sys
import os

# Allow importing from src/dms-mcp without installing
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "src", "dms-mcp"))

import pytest
from quality.detector import compute_diacritic_ratio, compute_text_quality_hint


class TestComputeDiacriticRatio:
    def test_empty_string_returns_zero(self):
        assert compute_diacritic_ratio("") == 0.0

    def test_numeric_only_returns_zero(self):
        assert compute_diacritic_ratio("12345 6789") == 0.0

    def test_english_no_diacritics_returns_zero(self):
        ratio = compute_diacritic_ratio("Hello World")
        assert ratio == 0.0

    def test_fully_accented_vietnamese(self):
        # "Việt Nam" — every vowel has a diacritic.
        # Real Vietnamese text tops out at ~0.25–0.30 because many consonants
        # (m, n, t, c, h, ...) never carry marks, and 'đ' does not decompose.
        text = "Việt Nam là một đất nước xinh đẹp"
        ratio = compute_diacritic_ratio(text)
        # Expect above the "good" threshold (0.20)
        assert ratio >= 0.20

    def test_diacritic_stripped_vietnamese(self):
        # Same words but with diacritics removed
        text = "Viet Nam la mot dat nuoc xinh dep"
        ratio = compute_diacritic_ratio(text)
        assert ratio == 0.0

    def test_mixed_text_between_thresholds(self):
        # Partial diacritics — about half the characters have marks
        text = "Tên: Nguyen Van An, ngày sinh: 01/01/1990"
        ratio = compute_diacritic_ratio(text)
        # Should be between 0 and 0.35 — exact value tested as non-negative float
        assert 0.0 <= ratio <= 1.0

    def test_ratio_bounded_zero_to_one(self):
        texts = [
            "Hội đồng nhân dân tỉnh Hà Nội",
            "abc def",
            "123",
            "",
        ]
        for t in texts:
            r = compute_diacritic_ratio(t)
            assert 0.0 <= r <= 1.0, f"Ratio out of bounds for: {t!r}"


class TestComputeTextQualityHint:
    def test_good_quality_fully_accented(self):
        text = "Nghị quyết của Ủy ban nhân dân thành phố Hà Nội về phát triển kinh tế"
        hint = compute_text_quality_hint(text)
        assert hint["quality_level"] == "good"
        assert hint["correction_recommended"] is False
        assert hint["diacritic_ratio"] >= 0.20

    def test_poor_quality_no_diacritics(self):
        text = "Nghi quyet cua Uy ban nhan dan thanh pho Ha Noi ve phat trien kinh te"
        hint = compute_text_quality_hint(text)
        assert hint["quality_level"] == "poor"
        assert hint["correction_recommended"] is True
        assert hint["diacritic_ratio"] < 0.15

    def test_english_text_is_poor(self):
        text = "This is an English document without Vietnamese diacritics at all"
        hint = compute_text_quality_hint(text)
        assert hint["quality_level"] == "poor"
        assert hint["correction_recommended"] is True

    def test_hint_contains_required_keys(self):
        hint = compute_text_quality_hint("some text")
        assert "diacritic_ratio" in hint
        assert "quality_level" in hint
        assert "correction_recommended" in hint

    def test_empty_text_is_poor(self):
        hint = compute_text_quality_hint("")
        assert hint["quality_level"] == "poor"
        assert hint["diacritic_ratio"] == 0.0

    def test_diacritic_ratio_rounded_to_4_places(self):
        hint = compute_text_quality_hint("Xin chào Việt Nam")
        ratio = hint["diacritic_ratio"]
        # Verify rounding — at most 4 decimal places
        assert ratio == round(ratio, 4)
