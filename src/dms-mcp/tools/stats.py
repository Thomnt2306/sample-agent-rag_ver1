from __future__ import annotations

from datetime import datetime, timezone
from typing import Any

from fastmcp import Context, FastMCP

import client as dms_client
from client import DmsApiError
from tools._auth import get_bearer_token


def register(mcp: FastMCP) -> None:
    """Register statistics and search tools onto the MCP server instance."""

    @mcp.tool(
        annotations={
            "readOnlyHint": True,
            "destructiveHint": False,
            "idempotentHint": True,
        }
    )
    def get_document_statistics(ctx: Context) -> dict[str, Any]:
        """Return aggregate document counts grouped by status.

        Use this to understand the current state of the document queue before
        deciding how to allocate review effort.

        Returns:
            {
              total: int,
              by_status: {
                pending: int, processing: int,
                needs_review: int, completed: int, failed: int
              },
              last_updated: ISO-8601 timestamp
            }
        """
        statuses = ["pending", "processing", "needs_review", "completed", "failed"]
        by_status: dict[str, int] = {}
        total = 0
        token = get_bearer_token(ctx)

        try:
            for s in statuses:
                result = dms_client.list_documents(status=s, limit=1, offset=0, bearer_token=token)
                count = result.get("total", 0)
                by_status[s] = count
                total += count

            return {
                "total": total,
                "by_status": by_status,
                "last_updated": datetime.now(tz=timezone.utc).isoformat(),
            }
        except DmsApiError as exc:
            return {
                "status": "error",
                "reason": str(exc),
                "suggestion": "Check that DMS Engine is running.",
            }
