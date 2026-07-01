from __future__ import annotations

from datetime import datetime, timezone
from typing import Any

from fastmcp import Context, FastMCP

import client as dms_client
from client import DmsApiError
from tools._auth import get_bearer_token


def register(mcp: FastMCP) -> None:
    """Register workflow tools (approve/reject) onto the MCP server instance."""

    @mcp.tool(
        annotations={
            "readOnlyHint": False,
            "destructiveHint": False,
            "idempotentHint": True,
        }
    )
    def approve_document(ctx: Context, document_id: str) -> dict[str, Any]:
        """Mark a reviewed document as approved and move it to completed status.

        Call this after you have verified the extracted text quality is acceptable
        (either originally good or after correction).  This is the final step
        of the review workflow.  Safe to call multiple times (idempotent).

        Args:
            document_id: The document ID to approve.

        Returns:
            { id, status: "completed", approved_at }
        """
        token = get_bearer_token(ctx)
        try:
            dms_client.patch_document(document_id, {"status": "completed"}, bearer_token=token)
            return {
                "id": document_id,
                "status": "completed",
                "approved_at": datetime.now(tz=timezone.utc).isoformat(),
            }
        except DmsApiError as exc:
            return {
                "status": "error",
                "reason": str(exc),
                "suggestion": "Verify document_id with list_pending_documents.",
            }

    @mcp.tool(
        annotations={
            "readOnlyHint": False,
            "destructiveHint": False,
            "idempotentHint": True,
        }
    )
    def reject_document(ctx: Context, document_id: str, reason: str) -> dict[str, Any]:
        """Reject a document and set it to failed status with a mandatory reason.

        Use this when the document cannot be salvaged (illegible scan, wrong file,
        corrupt content, etc.).  A non-empty reason is required so the rejection
        is traceable.

        Args:
            document_id: The document ID to reject.
            reason: Non-empty explanation for the rejection.
                    Example: "Scan is too blurry to extract any text."

        Returns:
            { id, status: "failed", reason }
        """
        if not reason or not reason.strip():
            return {
                "status": "error",
                "reason": "A non-empty rejection reason is required.",
                "suggestion": "Provide a reason explaining why the document is rejected.",
            }

        token = get_bearer_token(ctx)
        try:
            import json

            doc = dms_client.get_document(document_id, bearer_token=token)
            existing_meta_raw = doc.get("metadata") or "{}"
            try:
                existing_meta: dict[str, Any] = (
                    json.loads(existing_meta_raw)
                    if isinstance(existing_meta_raw, str)
                    else existing_meta_raw
                )
            except (json.JSONDecodeError, TypeError):
                existing_meta = {}

            existing_meta["rejection_reason"] = reason
            dms_client.patch_document(
                document_id,
                {
                    "status": "failed",
                    "metadata": json.dumps(existing_meta),
                },
                bearer_token=token,
            )
            return {
                "id": document_id,
                "status": "failed",
                "reason": reason,
            }
        except DmsApiError as exc:
            return {
                "status": "error",
                "reason": str(exc),
                "suggestion": "Verify document_id with list_pending_documents.",
            }
