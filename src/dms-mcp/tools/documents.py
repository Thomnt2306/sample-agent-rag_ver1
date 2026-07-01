from __future__ import annotations

import json
import time
from typing import Any

from fastmcp import Context, FastMCP
from mcp.types import TextContent

import client as dms_client
from client import DmsApiError
from tools._auth import get_bearer_token

# Module-level cache for document types (TTL 60 seconds)
_doc_types_cache: list[dict[str, Any]] = []
_doc_types_cache_at: float = 0.0
_DOC_TYPES_TTL = 60.0


def _get_cached_doc_types(bearer_token: str | None) -> list[dict[str, Any]]:
    """Return cached document types, refreshing if TTL has expired."""
    global _doc_types_cache, _doc_types_cache_at
    if time.monotonic() - _doc_types_cache_at > _DOC_TYPES_TTL:
        _doc_types_cache = dms_client.list_document_types(active_only=True, bearer_token=bearer_token)
        _doc_types_cache_at = time.monotonic()
    return _doc_types_cache


def register(mcp: FastMCP) -> None:
    """Register document tools onto the MCP server instance."""

    @mcp.tool(
        annotations={
            "readOnlyHint": True,
            "destructiveHint": False,
            "idempotentHint": True,
        }
    )
    def search_documents(
        ctx: Context,
        q: str | None = None,
        doc_type: str | None = None,
        issuing_org: str | None = None,
        signer: str | None = None,
        retention_period: str | None = None,
        issued_from: str | None = None,
        issued_to: str | None = None,
        status: str | None = None,
        limit: int = 20,
        offset: int = 0,
    ) -> dict[str, Any]:
        """List and search documents using keyword LIKE search and/or advanced filters.

        This tool allows you to pass an empty keyword query and none filters to search and list all documents, or you can provide any combination of filters to narrow down the results.  
        The more filters you provide, the fewer results you'll get.

        At least one of q, doc_type, issuing_org, signer, retention_period,
        issued_from, issued_to, or status must be provided.

        When q is provided, documents are matched against subject (trích yếu),
        doc_number (số ký hiệu), extracted_text, summarized_text,
        document_code (mã tài liệu), and dossier_code (mã hồ sơ).

        When q is empty or not provided, filters are applied without keyword matching, 
        allowing you to list documents by type, issuing organisation, signer, retention period, issue date range, and/or status.

        Args:
            q: Free-text keyword (optional). Partial match across subject,
               doc_number, extracted_text, summarized_text, document_code,
               dossier_code.
            doc_type: Filter by document type code (e.g. "quyet_dinh", "cong_van").
                      Use list_document_types to discover valid codes.
            issuing_org: Filter by issuing organisation name (partial match).
            signer: Filter by signer name (partial match, e.g. "Nguyễn Văn A").
            retention_period: Filter by retention period: "10y", "20y", "50y",
                              or "permanent".
            issued_from: Filter documents issued on or after this date (YYYY-MM-DD).
            issued_to: Filter documents issued on or before this date (YYYY-MM-DD).
            status: Filter by processing status: "pending", "processing",
                    "completed", "needs_review", or "failed".
            limit: Max results per page (1–100, default 20).
            offset: Pagination offset (default 0).

        Returns:
            {
              results: [...],  # list of matching DocumentRecord objects
              total: int,
              limit: int,
              offset: int,
            }
        """
        limit = max(1, min(limit, 100))
        offset = max(0, offset)
        token = get_bearer_token(ctx)

        try:
            result = dms_client.search_documents(
                q=q,
                limit=limit,
                offset=offset,
                doc_type=doc_type,
                issuing_org=issuing_org,
                signer=signer,
                retention_period=retention_period,
                issued_from=issued_from,
                issued_to=issued_to,
                status=status,
                bearer_token=token,
            )
            return result
        except DmsApiError as exc:
            return {
                "status": "error",
                "reason": str(exc),
                "suggestion": (
                    "Provide at least one filter (q, doc_type, issuing_org, signer, etc.). "
                    "Check DMS Engine is running."
                ),
            }

    @mcp.tool(
        annotations={
            "readOnlyHint": True,
            "destructiveHint": False,
            "idempotentHint": True,
        }
    )
    def list_document_types(ctx: Context) -> list[dict[str, Any]]:
        """Return the list of active document type codes and names.

        Use this to discover valid values for the doc_type parameter in other
        tools (search_documents, update_document_metadata, list_pending_documents).

        Results are cached for 60 seconds per server instance.

        Returns:
            List of { id, code, name, description } objects for active types.
        """
        token = get_bearer_token(ctx)
        try:
            return _get_cached_doc_types(bearer_token=token)
        except DmsApiError as exc:
            return [{"status": "error", "reason": str(exc)}]


    @mcp.tool(
        annotations={
            "readOnlyHint": False,
            "destructiveHint": False,
            "idempotentHint": True,
        }
    )
    def update_document_text(
        ctx: Context,
        document_id: str,
        corrected_text: str,
        correction_note: str | None = None,
    ) -> dict[str, Any]:
        """Replace the OCR-extracted text with a corrected version.

        Use this after calling get_document_for_review when
        text_quality_hint.correction_recommended is true.  Pass the full
        corrected Vietnamese text.  Optionally include a note explaining
        what was corrected.

        Args:
            document_id: The document ID to update.
            corrected_text: The corrected full text to store.
            correction_note: Optional human-readable note about what was changed.

        Returns:
            { id, status: "updated", text_length_before, text_length_after }
        """
        token = get_bearer_token(ctx)
        try:
            # Get current doc to measure before length
            doc = dms_client.get_document(document_id, bearer_token=token)
            text_before = doc.get("extractedText") or doc.get("extracted_text") or ""

            fields: dict[str, Any] = {"extracted_text": corrected_text}

            if correction_note:
                # Merge correction_note into existing metadata
                existing_meta_raw = doc.get("metadata") or "{}"
                try:
                    existing_meta: dict[str, Any] = (
                        json.loads(existing_meta_raw)
                        if isinstance(existing_meta_raw, str)
                        else existing_meta_raw
                    )
                except (json.JSONDecodeError, TypeError):
                    existing_meta = {}
                existing_meta["correction_note"] = correction_note
                fields["metadata"] = json.dumps(existing_meta)

            dms_client.patch_document(document_id, fields, bearer_token=token)
            return {
                "id": document_id,
                "status": "updated",
                "text_length_before": len(text_before),
                "text_length_after": len(corrected_text),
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
    def update_document_summary(
        ctx: Context,
        document_id: str,
        summary_text: str,
    ) -> dict[str, Any]:
        """Save an AI-generated summary for a document.

        Workflow:
          1. Call get_document_for_review(document_id) to read the extracted_text.
          2. Generate a concise Vietnamese summary of the content (3–5 sentences).
             Use the summarize_document_content prompt as guidance if needed.
          3. Call this tool with the generated summary to persist it.

        The summary is stored in the document's summarized_text field and is
        immediately available in subsequent get_document_for_review calls.

        Args:
            document_id: The document ID to update.
            summary_text: The concise summary text to store (non-empty, Vietnamese preferred).

        Returns:
            { id, status: "updated", summary_length }
        """
        if not summary_text or not summary_text.strip():
            return {
                "status": "error",
                "reason": "summary_text must not be empty.",
                "suggestion": (
                    "Call get_document_for_review first to read the document text, "
                    "then generate a summary and pass it here."
                ),
            }

        token = get_bearer_token(ctx)
        try:
            dms_client.patch_document_summary(document_id, summary_text, bearer_token=token)
            return {
                "id": document_id,
                "status": "updated",
                "summary_length": len(summary_text),
            }
        except DmsApiError as exc:
            return {
                "status": "error",
                "reason": str(exc),
                "suggestion": "Verify document_id with list_pending_documents.",
            }
