from __future__ import annotations

import logging
from contextlib import asynccontextmanager

from fastapi import FastAPI
from fastapi.staticfiles import StaticFiles

import config
from auth.middleware import JwtAuthMiddleware
from auth.router import router as auth_router
from db.schema import init_db
from db.store import seed_llm_config_from_env

# ── Logging setup ────────────────────────────────────────────────────────────
logging.basicConfig(
    level=config.LOG_LEVEL.upper(),
    format="%(asctime)s [%(levelname)-10s] %(name)s — %(message)s",
    datefmt="%Y-%m-%dT%H:%M:%S",
)
logger = logging.getLogger(__name__)

@asynccontextmanager
async def lifespan(app: FastAPI):
    # Startup
    logger.info(
        "DMS Chatbot starting up | DMS_ENGINE_URL=%s | CHATBOT_BASE_URL=%s | AUTH_MODE=%s",
        config.DMS_ENGINE_URL, config.CHATBOT_BASE_URL, config.AUTH_MODE,
    )
    await init_db()
    await seed_llm_config_from_env()
    # Load MCP tools (lazy — errors are handled in tools.py)
    try:
        from agent.tools import load_mcp_tools
        await load_mcp_tools()
        logger.info("MCP tools loaded successfully")
    except Exception as exc:  # noqa: BLE001
        logger.warning("MCP tools not loaded at startup: %s", exc)
    yield
    # Shutdown
    logger.info("DMS Chatbot shutting down")


app = FastAPI(title="DMS Chatbot", version="1.0.0", lifespan=lifespan)

# ── Auth middleware (runs before every request) ──────────────────────────────
app.add_middleware(JwtAuthMiddleware)

# Routers
from api.sessions import router as sessions_router  # noqa: E402
from api.chat import router as chat_router          # noqa: E402
from api.llm_configs import router as llm_configs_router  # noqa: E402

app.include_router(auth_router)
app.include_router(sessions_router, prefix="/api")
app.include_router(chat_router, prefix="/api")
app.include_router(llm_configs_router, prefix="/api")

# Serve frontend static files
app.mount("/", StaticFiles(directory="static", html=True), name="static")


if __name__ == "__main__":
    import uvicorn
    uvicorn.run("main:app", host=config.HOST, port=config.PORT, reload=True)
