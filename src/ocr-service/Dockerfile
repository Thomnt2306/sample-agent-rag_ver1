# ── OCR Service ────────────────────────────────────────────────
# Base: python:3.11-slim (Debian Bookworm slim)
FROM python:3.11-slim

# System libraries required by PaddleOCR, PyMuPDF and Pillow
RUN apt-get update && apt-get install -y --no-install-recommends \
        libglib2.0-0 \
        libgomp1 \
        libgl1 \
        libgthread-2.0-0 \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

# ── Install Python dependencies ────────────────────────────────
# 1. PaddlePaddle from its own PyPI mirror (CPU-only build)
#    Installed first so it gets a dedicated layer for caching.
RUN pip install --no-cache-dir \
        paddlepaddle==3.2.0 \
        --index-url https://www.paddlepaddle.org.cn/packages/stable/cpu/

# 2. Remaining dependencies from requirements.txt
#    The paddlepaddle line is excluded here to avoid re-install
#    with the non-standard inline -i flag it contains.
COPY requirements.txt .
RUN grep -v "^paddlepaddle" requirements.txt \
    | pip install --no-cache-dir -r /dev/stdin

# ── Copy application source ─────────────────────────────────────
COPY . .

# PaddleOCR caches model weights here; mount a volume to persist across restarts.
VOLUME ["/root/.paddlex"]

EXPOSE 8000

# Run with uvicorn directly (no reload in production)
CMD ["uvicorn", "main:app", "--host", "0.0.0.0", "--port", "8000"]
