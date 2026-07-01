# syntax=docker/dockerfile:1
FROM python:3.11-slim

# Tránh Python buffering, tránh .pyc files
ENV PYTHONUNBUFFERED=1 \
    PYTHONDONTWRITEBYTECODE=1 \
    PIP_NO_CACHE_DIR=1

WORKDIR /app

# Cài system deps (chromadb cần sqlite3 mới)
RUN apt-get update && apt-get install -y --no-install-recommends \
    build-essential \
    libsqlite3-dev \
    && rm -rf /var/lib/apt/lists/*

# Cài Python dependencies trước (tận dụng Docker layer cache)
COPY requirements.txt .
RUN pip install --upgrade pip && pip install -r requirements.txt

# Copy source
COPY src/ ./src/

# Tạo thư mục data
RUN mkdir -p /app/data/chroma

# Non-root user
RUN useradd -m appuser && chown -R appuser /app
USER appuser

EXPOSE 8000

CMD ["python", "-m", "uvicorn", "src.rag_service.main:app", \
     "--host", "0.0.0.0", "--port", "8000", "--workers", "1"]
