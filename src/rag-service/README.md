# RAG Service

HTTP API cung cấp khả năng hỏi đáp thông minh trên tài liệu đã OCR, tích hợp vào stack `sample-agent`.

- **Embedding model:** `BAAI/bge-m3` (hỗ trợ tiếng Việt, đa ngôn ngữ)
- **Vector DB:** ChromaDB (persistent, local)
- **LLM:** Claude API (Anthropic)
- **Hybrid search:** kết hợp vector similarity + FTS5 của DMS Engine
- **Framework:** FastAPI + Uvicorn
- **Port mặc định:** `8000` (host: `8091`)

---

## Cấu trúc thư mục

```
src/rag-service/
├── src/rag_service/
│   ├── __init__.py
│   ├── config.py       # Settings từ env vars
│   ├── models.py       # Pydantic schemas
│   ├── ingestion.py    # Chunking + embedding + ChromaDB
│   ├── retrieval.py    # Vector search + hybrid + Claude API
│   └── main.py         # FastAPI app + endpoints
├── requirements.txt
├── Dockerfile
└── README.md
```

Patch cho DMS Engine (C#):
```
dms-engine-patch/
├── RagIndexingService.cs   # Service gọi rag-service webhook
└── Program_patch.cs        # Hướng dẫn đăng ký DI + điểm tích hợp
```

---

## Biến môi trường

| Biến | Mặc định | Mô tả |
|------|----------|-------|
| `ANTHROPIC_API_KEY` | *(bắt buộc)* | API key Anthropic |
| `EMBEDDING_MODEL` | `BAAI/bge-m3` | Hugging Face model ID |
| `EMBEDDING_DEVICE` | `cpu` | `cpu` hoặc `cuda` |
| `CHROMA_PERSIST_DIR` | `/app/data/chroma` | Thư mục lưu vector DB |
| `CHROMA_COLLECTION` | `dms_documents` | Tên collection |
| `CHUNK_SIZE` | `500` | Số ký tự tối đa mỗi chunk |
| `CHUNK_OVERLAP` | `80` | Overlap giữa 2 chunk |
| `LLM_MODEL` | `claude-sonnet-4-6` | Claude model |
| `LLM_MAX_TOKENS` | `1024` | Max tokens output |
| `DMS_ENGINE_URL` | `http://dms-engine:9090` | URL DMS Engine (hybrid FTS) |
| `DMS_SERVICE_TOKEN` | *(rỗng)* | Bearer token gọi DMS Engine |
| `WEBHOOK_SECRET` | *(rỗng)* | HMAC secret xác thực webhook |
| `LOG_LEVEL` | `info` | Logging level |

---

## Chạy local

```bash
# Cài dependencies
pip install -r src/rag-service/requirements.txt

# Set env
export ANTHROPIC_API_KEY=sk-ant-...

# Chạy (từ thư mục gốc repo)
cd src/rag-service
python -m uvicorn src.rag_service.main:app --host 0.0.0.0 --port 8000 --reload
```

Swagger UI: `http://localhost:8000/docs`

---

## Chạy với Docker Compose

```bash
# Copy .env và thêm ANTHROPIC_API_KEY
cp .env.example .env
echo "ANTHROPIC_API_KEY=sk-ant-..." >> .env

# Khởi động toàn bộ stack + rag-service
docker compose -f docker-compose.yml -f docker-compose.rag.yml up --build -d

# Kiểm tra
curl http://localhost:8091/health
```

---

## API Endpoints

### `GET /health`

Kiểm tra service và thống kê collection.

```json
{
  "status": "ok",
  "version": "0.1.0",
  "embedding_model": "BAAI/bge-m3",
  "collection_stats": {
    "total_chunks": 142,
    "total_documents": 18,
    "embedding_model": "BAAI/bge-m3",
    "collection_name": "dms_documents"
  }
}
```

---

### `POST /index` — Index tài liệu (async, webhook)

DMS Engine gọi endpoint này tự động sau khi OCR xong.

**Request:**
```json
{
  "doc_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "extracted_text": "CHÍNH PHỦ\n39/2022/ND-CP\n...",
  "doc_type": "Nghị định",
  "file_name": "nd-39-2022.pdf",
  "entities": {
    "so_van_ban": "39/2022/ND-CP",
    "ngay_ky": "06/05/2022",
    "co_quan_ban_hanh": "CHÍNH PHỦ"
  }
}
```

**Response `202 Accepted`:**
```json
{
  "doc_id": "3fa85f64-...",
  "chunk_count": 0,
  "status": "indexing"
}
```

---

### `POST /index/sync` — Index đồng bộ (blocking, dùng test)

Giống `/index` nhưng chờ đến khi xong và trả về `chunk_count` thực tế.

---

### `DELETE /index/{doc_id}` — Xoá tài liệu

```bash
curl -X DELETE http://localhost:8091/index/3fa85f64-5717-4562-b3fc-2c963f66afa6
```

---

### `POST /qa` — Hỏi đáp thông minh

**Request:**
```json
{
  "question": "Nghị định 39/2022/ND-CP quy định gì về nuôi con nuôi?",
  "top_k": 5,
  "doc_ids": null,
  "use_hybrid": true,
  "stream": false
}
```

**Response:**
```json
{
  "answer": "Theo Nghị định 39/2022/NĐ-CP [1], quy định về nuôi con nuôi ...",
  "sources": [
    {
      "doc_id": "3fa85f64-...",
      "chunk_index": 3,
      "text": "Điều 5. Điều kiện nuôi con nuôi...",
      "score": 0.8721,
      "doc_type": "Nghị định",
      "file_name": "nd-39-2022.pdf"
    }
  ],
  "model": "claude-sonnet-4-6",
  "question": "Nghị định 39/2022/ND-CP quy định gì về nuôi con nuôi?",
  "elapsed_ms": 1243
}
```

**Streaming (SSE):**
```bash
curl -X POST http://localhost:8091/qa \
  -H "Content-Type: application/json" \
  -d '{"question": "Nội dung chính của văn bản?", "stream": true}'
```

---

## Tích hợp DMS Engine (C#)

1. Copy `dms-engine-patch/RagIndexingService.cs` vào `src/dms-engine/Services/`
2. Thêm đăng ký DI theo hướng dẫn trong `dms-engine-patch/Program_patch.cs`
3. Inject `IRagIndexingService` vào `OcrService` và `DocumentsController`
4. Gọi `IndexAsync` sau khi cập nhật `status = "completed"`
5. Gọi `DeleteAsync` trong handler xoá document

---

## Hybrid Search

Rag-service kết hợp 2 nguồn kết quả bằng **Reciprocal Rank Fusion (RRF)**:

- **Vector search** (ChromaDB cosine): nắm bắt ngữ nghĩa, hoạt động tốt với câu hỏi diễn đạt khác từ ngữ trong tài liệu.
- **FTS5 keyword search** (DMS Engine): chính xác với thuật ngữ chuyên ngành, số văn bản, tên cơ quan.

Tắt hybrid: `"use_hybrid": false` trong request — chỉ dùng vector search.
