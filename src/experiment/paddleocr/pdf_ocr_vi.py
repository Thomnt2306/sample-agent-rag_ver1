#!/usr/bin/env python3
"""
pdf_ocr_vi.py — Trích xuất văn bản tiếng Việt từ PDF bằng PaddleOCR
Dùng PyMuPDF (fitz) để chuyển PDF → ảnh, KHÔNG cần cài poppler.
Tương thích: Windows 11 / macOS / Linux

Cài đặt:
    pip install paddlepaddle paddleocr pymupdf pillow tqdm

Sử dụng:
    python pdf_ocr_vi.py input.pdf
    python pdf_ocr_vi.py input.pdf --dpi 300
    python pdf_ocr_vi.py input.pdf --output ket_qua.txt
    python pdf_ocr_vi.py input.pdf --pages 1-5
    python pdf_ocr_vi.py input.pdf --gpu --confidence 0.8
    python pdf_ocr_vi.py input.pdf --annotate   # lưu ảnh có khung nhận dạng
"""

import argparse
import os
import sys
import time
from pathlib import Path


# ─────────────────────────────────────────────
# Kiểm tra thư viện
# ─────────────────────────────────────────────
def check_dependencies():
    missing = []
    for pkg, import_name in [
        ("paddleocr", "paddleocr"),
        ("pymupdf", "fitz"),
        ("Pillow", "PIL"),
        ("tqdm", "tqdm"),
    ]:
        try:
            __import__(import_name)
        except ImportError:
            missing.append(pkg)
    if missing:
        print("❌ Thiếu thư viện. Chạy lệnh sau để cài:")
        print(f"   pip install {' '.join(missing)}")
        sys.exit(1)


# ─────────────────────────────────────────────
# Parse tham số đầu vào
# ─────────────────────────────────────────────
def parse_args():
    parser = argparse.ArgumentParser(
        description="Trích xuất văn bản tiếng Việt từ PDF bằng PaddleOCR",
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog="""
Ví dụ:
  python pdf_ocr_vi.py scan.pdf
  python pdf_ocr_vi.py scan.pdf --dpi 300 --output result.txt
  python pdf_ocr_vi.py scan.pdf --pages 1-3
  python pdf_ocr_vi.py scan.pdf --annotate --confidence 0.7
        """,
    )
    parser.add_argument("pdf", help="Đường dẫn tới file PDF đầu vào")
    parser.add_argument(
        "--output", "-o",
        default=None,
        help="File lưu kết quả (mặc định: <tên_pdf>_ocr.txt)",
    )
    parser.add_argument(
        "--dpi", "-d",
        type=int,
        default=200,
        help="Độ phân giải khi chuyển PDF → ảnh (mặc định: 200, khuyến nghị: 200-300)",
    )
    parser.add_argument(
        "--pages", "-p",
        default=None,
        help="Phạm vi trang cần xử lý, VD: 1-5 hoặc 2 (mặc định: tất cả)",
    )
    parser.add_argument(
        "--gpu",
        action="store_true",
        help="Dùng GPU nếu có (mặc định: CPU)",
    )
    parser.add_argument(
        "--confidence", "-c",
        type=float,
        default=0.5,
        help="Ngưỡng độ tin cậy tối thiểu 0-1 (mặc định: 0.5)",
    )
    parser.add_argument(
        "--annotate", "-a",
        action="store_true",
        help="Lưu ảnh có vẽ bounding box kết quả nhận dạng",
    )
    parser.add_argument(
        "--no-angle-cls",
        action="store_true",
        help="Tắt phát hiện góc xoay (nhanh hơn nhưng kém chính xác hơn với ảnh xoay)",
    )
    return parser.parse_args()


# ─────────────────────────────────────────────
# Phân tích tham số pages
# ─────────────────────────────────────────────
def parse_page_range(pages_str, total_pages):
    """Chuyển '1-5' hoặc '3' thành list index (0-based)."""
    if pages_str is None:
        return list(range(total_pages))
    try:
        if "-" in pages_str:
            start, end = pages_str.split("-")
            start = max(1, int(start))
            end = min(total_pages, int(end))
            return list(range(start - 1, end))
        else:
            page = int(pages_str)
            if 1 <= page <= total_pages:
                return [page - 1]
    except ValueError:
        pass
    print(f"⚠️  Tham số --pages '{pages_str}' không hợp lệ. Xử lý tất cả các trang.")
    return list(range(total_pages))


# ─────────────────────────────────────────────
# OCR từng trang
# ─────────────────────────────────────────────
def ocr_page(ocr_engine, img_path, confidence_threshold):
    """Trả về list các dòng văn bản và dict thống kê."""
    results = ocr_engine.predict(img_path)
    lines = []
    low_conf_count = 0
    total_count = 0

    for res in results:
        texts = res["rec_texts"]
        scores = res["rec_scores"]
        total_count += len(texts)
        for text, conf in zip(texts, scores):
            if conf >= confidence_threshold:
                lines.append(text)
            else:
                low_conf_count += 1

    return lines, {"total": total_count,
                   "accepted": len(lines),
                   "rejected": low_conf_count}


# ─────────────────────────────────────────────
# Lưu ảnh annotated (tùy chọn)
# ─────────────────────────────────────────────
def save_annotated(img_path, results, output_dir, page_num):
    try:
        from PIL import Image, ImageDraw, ImageFont

        if not results:
            return

        img = Image.open(img_path).convert("RGB")
        draw = ImageDraw.Draw(img)

        font_candidates = [
            "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            "/System/Library/Fonts/Helvetica.ttc",
            "C:/Windows/Fonts/arial.ttf",
        ]
        font_path = next((f for f in font_candidates if os.path.exists(f)), None)
        try:
            font = ImageFont.truetype(font_path, size=14) if font_path else ImageFont.load_default()
        except Exception:
            font = ImageFont.load_default()

        for res in results:
            for poly, text, score in zip(
                res.get("dt_polys", []),
                res.get("rec_texts", []),
                res.get("rec_scores", []),
            ):
                pts = [(int(p[0]), int(p[1])) for p in poly]
                draw.polygon(pts, outline=(0, 255, 0))
                draw.text((pts[0][0], max(0, pts[0][1] - 15)),
                          f"{text} ({score:.2f})", fill=(255, 0, 0), font=font)

        out_path = os.path.join(output_dir, f"annotated_page_{page_num:03d}.png")
        img.save(out_path)
        print(f"   🖼️  Ảnh annotated: {out_path}")
    except Exception as e:
        print(f"   ⚠️  Không thể lưu ảnh annotated: {e}")


# ─────────────────────────────────────────────
# Hàm chính
# ─────────────────────────────────────────────
def main():
    check_dependencies()
    args = parse_args()

    # Kiểm tra file PDF
    pdf_path = Path(args.pdf)
    if not pdf_path.exists():
        print(f"❌ Không tìm thấy file: {pdf_path}")
        sys.exit(1)
    if pdf_path.suffix.lower() != ".pdf":
        print(f"⚠️  File không có đuôi .pdf: {pdf_path}")

    # Xác định file output
    output_path = args.output or str(pdf_path.with_suffix("")) + "_ocr.txt"

    print("=" * 60)
    print("  PaddleOCR — Nhận dạng văn bản tiếng Việt")
    print("=" * 60)
    print(f"  📄 File PDF   : {pdf_path}")
    print(f"  💾 Kết quả    : {output_path}")
    print(f"  🖼️  DPI         : {args.dpi}")
    print(f"  🔒 Confidence : ≥ {args.confidence}")
    print(f"  ⚙️  GPU          : {'Có' if args.gpu else 'Không'}")
    print("=" * 60)

    # Mở PDF bằng PyMuPDF (không cần poppler)
    print("\n📸 Đang mở PDF bằng PyMuPDF...")
    try:
        import fitz  # PyMuPDF
        pdf_doc = fitz.open(str(pdf_path))
    except Exception as e:
        print(f"❌ Lỗi khi mở PDF: {e}")
        sys.exit(1)

    total_pages = pdf_doc.page_count
    print(f"   ✓ Tổng số trang: {total_pages}")

    # Xác định các trang cần xử lý
    page_indices = parse_page_range(args.pages, total_pages)
    print(f"   ✓ Trang sẽ xử lý: {len(page_indices)} trang")

    # Khởi tạo PaddleOCR
    print("\n🤖 Đang khởi tạo PaddleOCR (lần đầu sẽ tải model ~100MB)...")
    try:
        from paddleocr import PaddleOCR
        ocr = PaddleOCR(
            text_detection_model_name="PP-OCRv5_mobile_det", # using model optimized for mobile devices
            text_recognition_model_name="PP-OCRv5_mobile_rec",
            lang="vi",
            use_doc_orientation_classify=False,
            use_doc_unwarping=False,
            use_textline_orientation=not args.no_angle_cls,
        )
        print("   ✓ Khởi tạo thành công")
    except Exception as e:
        print(f"❌ Lỗi khởi tạo PaddleOCR: {e}")
        sys.exit(1)

    # Hệ số zoom từ DPI
    zoom = args.dpi / 72.0
    mat = fitz.Matrix(zoom, zoom)

    # ── Pha 1: Ghi toàn bộ ảnh ra đĩa trước ─────────────────────────
    images_dir = pdf_path.parent / (pdf_path.stem + "_images")
    images_dir.mkdir(exist_ok=True)
    annotate_dir = str(pdf_path.parent / (pdf_path.stem + "_annotated")) if args.annotate else None
    if args.annotate:
        os.makedirs(annotate_dir, exist_ok=True)

    print(f"\n📸 Đang ghi ảnh ra thư mục: {images_dir}")
    img_paths = []
    for idx in page_indices:
        page_num = idx + 1
        img_file = str(images_dir / f"page_{page_num:03d}.png")
        page = pdf_doc[idx]
        pix = page.get_pixmap(matrix=mat, alpha=False)
        pix.save(img_file)
        img_paths.append((idx, img_file))
        print(f"   ✓ Trang {page_num:03d} → {img_file}")
    pdf_doc.close()
    print(f"   ✓ Đã ghi {len(img_paths)} ảnh")

    # ── Pha 2: Nhận dạng văn bản ─────────────────────────────────────
    print(f"\n🔍 Đang nhận dạng văn bản...\n")
    all_text = []
    total_stats = {"total": 0, "accepted": 0, "rejected": 0}
    start_time = time.time()

    try:
        from tqdm import tqdm
        iterator = tqdm(img_paths, desc="Xử lý trang", unit="trang")
    except ImportError:
        iterator = img_paths

    for idx, img_file in iterator:
        page_num = idx + 1

        # OCR
        lines, stats = ocr_page(ocr, img_file, args.confidence)

        # Cập nhật thống kê
        for k in total_stats:
            total_stats[k] += stats[k]

        # Gộp văn bản
        page_text = "\n".join(lines)
        all_text.append(f"{'─'*50}\n[TRANG {page_num}]\n{'─'*50}\n{page_text}\n")

        # Lưu ảnh annotated nếu cần
        if args.annotate:
            raw_results = ocr.predict(img_file)
            save_annotated(img_file, raw_results, annotate_dir, page_num)

    # Lưu kết quả
    elapsed = time.time() - start_time
    header = (
        f"# Kết quả OCR — PaddleOCR (lang=vi)\n"
        f"# File: {pdf_path.name}\n"
        f"# Ngày xử lý: {time.strftime('%Y-%m-%d %H:%M:%S')}\n"
        f"# Tổng trang xử lý: {len(page_indices)}/{total_pages}\n"
        f"# DPI: {args.dpi} | Confidence threshold: {args.confidence}\n"
        f"# Dòng nhận dạng: {total_stats['accepted']} chấp nhận, "
        f"{total_stats['rejected']} loại (confidence thấp)\n"
        f"# Thời gian xử lý: {elapsed:.1f}s\n"
        f"{'='*60}\n\n"
    )

    with open(output_path, "w", encoding="utf-8") as f:
        f.write(header)
        f.write("\n".join(all_text))

    # Tóm tắt kết quả
    print(f"\n{'='*60}")
    print("  ✅ Hoàn thành!")
    print(f"{'='*60}")
    print(f"  📄 Trang đã xử lý : {len(page_indices)}")
    print(f"  ✅ Dòng chấp nhận  : {total_stats['accepted']}")
    print(f"  ⚠️  Dòng loại bỏ   : {total_stats['rejected']} (confidence < {args.confidence})")
    print(f"  ⏱️  Thời gian       : {elapsed:.1f}s ({elapsed/len(page_indices):.1f}s/trang)")
    print(f"  💾 Đã lưu tại      : {output_path}")
    print(f"  🖼️  Ảnh trang       : {images_dir}/")
    if args.annotate:
        print(f"  🖼️  Ảnh annotated   : {annotate_dir}/")
    print("=" * 60)


if __name__ == "__main__":
    main()