from __future__ import annotations

import logging

from fastmcp import Context

logger = logging.getLogger(__name__)


def get_bearer_token(ctx: Context) -> str | None:
    """Extract Bearer token from the incoming MCP HTTP request.

    FastMCP 3.x API: ctx.request_context.request.headers
    Falls back gracefully to None in stdio mode or when context is unavailable.
    The client.py functions then fall back to DMS_SERVICE_TOKEN.
    """
    try:
        rc = ctx.request_context
        if rc is not None and rc.request is not None:
            auth: str = rc.request.headers.get("authorization", "")
            if auth.lower().startswith("bearer "):
                logger.debug("get_bearer_token: extracted per-request bearer token")
                return auth[7:]
            logger.debug("get_bearer_token: no Authorization header; will use service token fallback")
        else:
            logger.debug("get_bearer_token: no request context (stdio mode?), using service token fallback")
    except Exception as exc:  # noqa: BLE001
        logger.debug("get_bearer_token: failed to extract token: %s", exc)
    return None
