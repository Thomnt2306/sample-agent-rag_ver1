from __future__ import annotations

import sys
from contextlib import asynccontextmanager
from pathlib import Path

# Add the service root to sys.path so all sub-packages resolve correctly
# when running as `python main.py` from any working directory.
_SERVICE_ROOT = Path(__file__).parent.resolve()
if str(_SERVICE_ROOT) not in sys.path:
    sys.path.insert(0, str(_SERVICE_ROOT))

from fastapi import FastAPI

import config
from api.routes import router
from engine import get_engine


@asynccontextmanager
async def lifespan(app: FastAPI):
    """Initialise the OCR engine once at startup (singleton warm-up)."""
    print(f"[ocr-service] Starting up — loading OCR engine '{config.OCR_ENGINE}' ...")
    engine = get_engine()
    print(f"[ocr-service] Engine ready: {engine.engine_name}")
    yield
    print("[ocr-service] Shutting down.")


app = FastAPI(
    title="OCR Service",
    description=(
        "Lightweight OCR HTTP API for the Agentic AI demo system.\n\n"
        "Supports PDF and image input, full-text extraction, and "
        "structured metadata extraction for Vietnamese administrative documents."
    ),
    version=config.SERVICE_VERSION,
    lifespan=lifespan,
)

app.include_router(router)


if __name__ == "__main__":
    import uvicorn

    uvicorn.run(
        "main:app",
        host="0.0.0.0",
        port=8000,
        reload=False,
        log_level="info",
    )
