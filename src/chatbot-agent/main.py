from __future__ import annotations

# set version for this project
version = "1.0.0"

import logging
from contextlib import asynccontextmanager

from fastapi import FastAPI

import config
from api.chat import router as chat_router
from api.health import router as health_router

# ── Logging setup ─────────────────────────────────────────────────────────────
logging.basicConfig(
    level=config.LOG_LEVEL.upper(),
    format="%(asctime)s [%(levelname)-10s] %(name)s — %(message)s",
    datefmt="%Y-%m-%dT%H:%M:%S",
)
logger = logging.getLogger(__name__)


@asynccontextmanager
async def lifespan(app: FastAPI):
    # Startup: load MCP tools eagerly
    logger.info(
        "chatbot-agent starting  | version=%s | MCP_SERVER_URL=%s | PORT=%d",
        version,
        config.MCP_SERVER_URL,
        config.PORT,
    )
    try:
        from agent.tools import load_mcp_tools
        await load_mcp_tools()
        logger.info("MCP tools loaded successfully")
    except Exception as exc:  # noqa: BLE001
        logger.warning("MCP tools not loaded at startup: %s", exc)
    yield
    logger.info("chatbot-agent shutting down")


app = FastAPI(
    title="chatbot-agent",
    version="1.0.0",
    description="Stateless LangGraph AI Agent — AX Chatbot Production",
    lifespan=lifespan,
)

app.include_router(chat_router)
app.include_router(health_router)


if __name__ == "__main__":
    import uvicorn

    uvicorn.run("main:app", host=config.HOST, port=config.PORT, reload=True)
