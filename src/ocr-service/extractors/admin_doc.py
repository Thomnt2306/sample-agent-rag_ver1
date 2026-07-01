from __future__ import annotations

import re


# ─── Document type keywords (longest match first for priority) ───────────────
_DOC_TYPES: list[tuple[str, str]] = [
    (r"ngh[iị]\s+quy[eế]t", "Nghị quyết"),
    (r"quy[eế]t\s+đ[iị]nh", "Quyết định"),
    (r"th[oô]ng\s+t\s*ư", "Thông tư"),
    (r"th[oô]ng\s+b[áa]o", "Thông báo"),
    (r"c[oô]ng\s+v[aă]n", "Công văn"),
    (r"ch[iỉ]\s+th[iị]", "Chỉ thị"),
    (r"ngh[iị]\s+đ[iị]nh", "Nghị định"),
    (r"ch[uư][oơ]ng\s+tr[iì]nh", "Chương trình"),
    (r"k[eế]\s+ho[aạ]ch", "Kế hoạch"),
]

# ─── Regex patterns ──────────────────────────────────────────────────────────

# Số/ký hiệu văn bản: VD "123/NQ-CP", "58/TTr-BTP", "39/2022/NĐ-CP"
_RE_SO_VAN_BAN = re.compile(
    r"\b(\d{1,5}[/-]\d{4}[/-][A-ZĐÀÁẢÃẠĂẮẰẲẴẶÂẤẦẨẪẬÈÉẺẼẸÊẾỀỂỄỆÌÍỈĨỊÒÓỎÕỌÔỐỒỔỖỘƠỚỜỞỠỢÙÚỦŨỤƯỨỪỬỮỰỲÝỶỸỴ/\-]+"
    r"|\d{1,5}[/][A-ZĐÀÁẢÃẠĂẮẰẲẴẶÂẤẦẨẪẬÈÉẺẼẸÊẾỀỂỄỆÌÍỈĨỊÒÓỎÕỌÔỐỒỔỖỘƠỚỜỞỠỢÙÚỦŨỤƯỨỪỬỮỰỲÝỶỸỴ/\-]+)\b",
    re.IGNORECASE,
)

# Ngày ký: VD "ngày 06 tháng 5 năm 2026", "06/05/2026", "06-05-2026"
_RE_NGAY_KY = re.compile(
    r"ng[àa]y\s+(\d{1,2})\s+th[aá]ng\s+(\d{1,2})\s+n[aă]m\s+(\d{4})"
    r"|(\d{1,2})[/\-](\d{1,2})[/\-](\d{4})",
    re.IGNORECASE,
)

# Cơ quan ban hành: dòng chứa "CHÍNH PHỦ", "BỘ", "ỦY BAN", "SỞ", "TỔNG CỤC"...
_RE_CO_QUAN = re.compile(
    r"^(ch[iíì]nh\s+ph[ủu]|b[ộo]\s+\w[\w\s]{0,40}|[ủu]y\s+ban[\w\s]{0,40}"
    r"|s[ởo]\s+\w[\w\s]{0,30}|t[ổo]ng\s+c[ụu]c[\w\s]{0,30}|c[ụu]c\s+\w[\w\s]{0,30}"
    r"|ubnd[\w\s]{0,30}|h[ộo]i\s+đ[ồo]ng[\w\s]{0,30})",
    re.IGNORECASE | re.MULTILINE,
)

# Người ký: thường nằm sau "TM." / "KT." / "Q." rồi tên dạng chữ hoa
_RE_NGUOI_KY = re.compile(
    r"(?:tm\.|kt\.|q\.\s*\w+|thay\s+m[aặ]t)[\s\S]{0,120}?\n\s*([A-ZĐÀÁẢÃẠĂẮẰẲẴẶÂẤẦẨẪẬÈÉẺẼẸÊẾỀỂỄỆÌÍỈĨỊÒÓỎÕỌÔỐỒỔỖỘƠỚỜỞỠỢÙÚỦŨỤƯỨỪỬỮỰỲÝỶỸỴ][a-zđàáảãạăắằẳẵặâấầẩẫậèéẻẽẹêếềểễệìíỉĩịòóỏõọôốồổỗộơớờởỡợùúủũụưứừửữựỳýỷỹỵA-ZĐÀÁẢÃẠĂẮẰẲẴẶÂẤẦẨẪẬÈÉẺẼẸÊẾỀỂỄỆÌÍỈĨỊÒÓỎÕỌÔỐỒỔỖỘƠỚỜỞỠỢÙÚỦŨỤƯỨỪỬỮỰỲÝỶỸỴ\s]{4,50})",
    re.IGNORECASE,
)

# Trích yếu: dòng sau "V/v", "Về việc", hoặc sau tiêu đề văn bản
_RE_TRICH_YEU = re.compile(
    r"(?:v[/\s]+v\s*|v[eề]\s+vi[eệ]c\s*[:\-]?\s*)(.{10,200})",
    re.IGNORECASE,
)


def _extract_so_van_ban(text: str) -> str | None:
    m = _RE_SO_VAN_BAN.search(text)
    return m.group(1).strip() if m else None


def _extract_ngay_ky(text: str) -> str | None:
    m = _RE_NGAY_KY.search(text)
    if not m:
        return None
    if m.group(1):  # "ngày DD tháng MM năm YYYY"
        return f"{int(m.group(1)):02d}/{int(m.group(2)):02d}/{m.group(3)}"
    # "DD/MM/YYYY" or "DD-MM-YYYY"
    return f"{int(m.group(4)):02d}/{int(m.group(5)):02d}/{m.group(6)}"


def _extract_co_quan_ban_hanh(text: str) -> str | None:
    m = _RE_CO_QUAN.search(text)
    return m.group(0).strip() if m else None


def _extract_nguoi_ky(text: str) -> str | None:
    m = _RE_NGUOI_KY.search(text)
    return m.group(1).strip() if m else None


def _extract_trich_yeu(text: str) -> str | None:
    m = _RE_TRICH_YEU.search(text)
    if not m:
        return None
    return m.group(1).strip().rstrip(".")


def _detect_loai_van_ban(text: str) -> str | None:
    lower = text.lower()
    for pattern, label in _DOC_TYPES:
        if re.search(pattern, lower):
            return label
    return None


def extract_admin_metadata(text: str) -> dict:
    """Extract Vietnamese administrative document metadata from OCR text.

    Returns a dict with keys:
        so_van_ban, ngay_ky, co_quan_ban_hanh, nguoi_ky, trich_yeu, loai_van_ban.
    Each value is a string or None if not found.
    Never raises — all extraction failures return None for the field.
    """
    result: dict[str, str | None] = {
        "so_van_ban": None,
        "ngay_ky": None,
        "co_quan_ban_hanh": None,
        "nguoi_ky": None,
        "trich_yeu": None,
        "loai_van_ban": None,
    }

    try:
        result["so_van_ban"] = _extract_so_van_ban(text)
    except Exception:
        pass

    try:
        result["ngay_ky"] = _extract_ngay_ky(text)
    except Exception:
        pass

    try:
        result["co_quan_ban_hanh"] = _extract_co_quan_ban_hanh(text)
    except Exception:
        pass

    try:
        result["nguoi_ky"] = _extract_nguoi_ky(text)
    except Exception:
        pass

    try:
        result["trich_yeu"] = _extract_trich_yeu(text)
    except Exception:
        pass

    try:
        result["loai_van_ban"] = _detect_loai_van_ban(text)
    except Exception:
        pass

    return result
