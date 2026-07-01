from __future__ import annotations

from fastapi import APIRouter
from agent.tools import get_tools_count

router = APIRouter(tags=["health"])


@router.get("/health")
async def health() -> dict:
    tools_loaded = get_tools_count()
    if tools_loaded > 0:
        return {"status": "healthy", "mcp_tools_loaded": tools_loaded}
    return {
        "status": "degraded",
        "mcp_tools_loaded": 0,
        "reason": "MCP tools not loaded — dms-mcp may be unreachable",
    }
