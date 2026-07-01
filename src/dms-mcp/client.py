from __future__ import annotations

import json
import logging
import time
from typing import Any

import httpx

from config import DMS_ENGINE_URL, DMS_SERVICE_TOKEN

logger = logging.getLogger(__name__)


class DmsApiError(Exception):
    """Raised when DMS Engine returns an error or is unreachable."""

    def __init__(self, message: str, status_code: int | None = None) -> None:
        super().__init__(message)
        self.status_code = status_code


def _make_client(bearer_token: str | None = None) -> httpx.Client:
    """Create an httpx client, optionally with an Authorization header.

    Token precedence: bearer_token (per-request, from MCP HTTP header)
    → DMS_SERVICE_TOKEN (env var, service-level fallback) → no auth.
    """
    token = bearer_token or DMS_SERVICE_TOKEN
    headers = {"Authorization": f"Bearer {token}"} if token else {}
    if token:
        source = "per-request" if bearer_token else "service-token"
        logger.debug("DMS client: auth=%s base_url=%s", source, DMS_ENGINE_URL)
    else:
        logger.debug("DMS client: no auth base_url=%s", DMS_ENGINE_URL)
    return httpx.Client(base_url=DMS_ENGINE_URL, timeout=30.0, headers=headers)


def list_documents(
    status: str | None = None,
    doc_type: str | None = None,
    limit: int = 20,
    offset: int = 0,
    bearer_token: str | None = None,
) -> dict[str, Any]:
    """GET /api/documents with optional filters."""
    params: dict[str, Any] = {"limit": limit, "offset": offset}
    if status:
        params["status"] = status
    if doc_type:
        params["doc_type"] = doc_type
    logger.info("list_documents: status=%s doc_type=%s limit=%d offset=%d", status, doc_type, limit, offset)
    t0 = time.monotonic()
    try:
        with _make_client(bearer_token) as client:
            r = client.get("/api/documents", params=params)
        r.raise_for_status()
        data = r.json()
        logger.info("list_documents: got %d items (%.0fms)", len(data.get("items", [])), (time.monotonic()-t0)*1000)
        return data
    except httpx.ConnectError as exc:
        logger.error("list_documents: cannot connect to DMS Engine at %s", DMS_ENGINE_URL)
        raise DmsApiError(
            f"Cannot connect to DMS Engine at {DMS_ENGINE_URL}. "
            "Check that the service is running."
        ) from exc
    except httpx.HTTPStatusError as exc:
        logger.error("list_documents: HTTP %d — %s", exc.response.status_code, exc.response.text[:200])
        raise DmsApiError(
            f"DMS Engine returned HTTP {exc.response.status_code}: {exc.response.text}",
            status_code=exc.response.status_code,
        ) from exc


def get_document(document_id: str, bearer_token: str | None = None) -> dict[str, Any]:
    """GET /api/documents/:id."""
    logger.info("get_document: id=%s", document_id)
    t0 = time.monotonic()
    try:
        with _make_client(bearer_token) as client:
            r = client.get(f"/api/documents/{document_id}")
        if r.status_code == 404:
            logger.warning("get_document: id=%s not found", document_id)
            raise DmsApiError(
                f"Document '{document_id}' not found. Call list_pending_documents first.",
                status_code=404,
            )
        r.raise_for_status()
        logger.debug("get_document: id=%s (%.0fms)", document_id, (time.monotonic()-t0)*1000)
        return r.json()
    except httpx.ConnectError as exc:
        logger.error("get_document: cannot connect to DMS Engine at %s", DMS_ENGINE_URL)
        raise DmsApiError(
            f"Cannot connect to DMS Engine at {DMS_ENGINE_URL}."
        ) from exc
    except httpx.HTTPStatusError as exc:
        logger.error("get_document: HTTP %d for id=%s", exc.response.status_code, document_id)
        raise DmsApiError(
            f"DMS Engine returned HTTP {exc.response.status_code}: {exc.response.text}",
            status_code=exc.response.status_code,
        ) from exc


def patch_document(
    document_id: str,
    fields: dict[str, Any],
    bearer_token: str | None = None,
) -> dict[str, Any]:
    """PATCH /api/documents/:id with the given fields."""
    try:
        with _make_client(bearer_token) as client:
            r = client.patch(
                f"/api/documents/{document_id}",
                content=json.dumps(fields),
                headers={"Content-Type": "application/json"},
            )
        if r.status_code == 404:
            raise DmsApiError(
                f"Document '{document_id}' not found.",
                status_code=404,
            )
        r.raise_for_status()
        return r.json()
    except httpx.ConnectError as exc:
        raise DmsApiError(
            f"Cannot connect to DMS Engine at {DMS_ENGINE_URL}."
        ) from exc
    except httpx.HTTPStatusError as exc:
        raise DmsApiError(
            f"DMS Engine returned HTTP {exc.response.status_code}: {exc.response.text}",
            status_code=exc.response.status_code,
        ) from exc


def search_documents(
    q: str | None = None,
    limit: int = 20,
    offset: int = 0,
    doc_type: str | None = None,
    issuing_org: str | None = None,
    retention_period: str | None = None,
    issued_from: str | None = None,
    issued_to: str | None = None,
    status: str | None = None,
    signer: str | None = None,
    bearer_token: str | None = None,
) -> dict[str, Any]:
    """POST /api/documents/search with optional keyword query and advanced filters."""
    logger.info(
        "search_documents: q=%r doc_type=%s issuing_org=%s signer=%s limit=%d offset=%d",
        q, doc_type, issuing_org, signer, limit, offset,
    )
    t0 = time.monotonic()
    params: dict[str, Any] = {"limit": limit, "offset": offset}
    if q:
        params["q"] = q
    if doc_type:
        params["doc_type"] = doc_type
    if issuing_org:
        params["issuing_org"] = issuing_org
    if signer:
        params["signer"] = signer
    if retention_period:
        params["retention_period"] = retention_period
    if issued_from:
        params["issued_from"] = issued_from
    if issued_to:
        params["issued_to"] = issued_to
    if status:
        params["status"] = status
    try:
        with _make_client(bearer_token) as client:
            r = client.post("/api/documents/search", json=params)
        r.raise_for_status()
        data = r.json()
        logger.info(
            "search_documents: got %d results (%.0fms)",
            len(data.get("results", [])),
            (time.monotonic()-t0)*1000,
        )
        return data
    except httpx.ConnectError as exc:
        logger.error("search_documents: cannot connect to DMS Engine")
        raise DmsApiError(
            f"Cannot connect to DMS Engine at {DMS_ENGINE_URL}."
        ) from exc
    except httpx.HTTPStatusError as exc:
        logger.error("search_documents: HTTP %d", exc.response.status_code)
        raise DmsApiError(
            f"DMS Engine returned HTTP {exc.response.status_code}: {exc.response.text}",
            status_code=exc.response.status_code,
        ) from exc


def patch_document_summary(
    document_id: str,
    summary_text: str | None,
    bearer_token: str | None = None,
) -> dict[str, Any]:
    """PATCH /api/documents/:id/summary — update summarized_text only."""
    logger.info("patch_document_summary: id=%s", document_id)
    try:
        with _make_client(bearer_token) as client:
            r = client.patch(
                f"/api/documents/{document_id}/summary",
                content=json.dumps({"summarized_text": summary_text}),
                headers={"Content-Type": "application/json"},
            )
        if r.status_code == 404:
            raise DmsApiError(
                f"Document '{document_id}' not found.",
                status_code=404,
            )
        r.raise_for_status()
        return r.json()
    except httpx.ConnectError as exc:
        raise DmsApiError(
            f"Cannot connect to DMS Engine at {DMS_ENGINE_URL}."
        ) from exc
    except httpx.HTTPStatusError as exc:
        raise DmsApiError(
            f"DMS Engine returned HTTP {exc.response.status_code}: {exc.response.text}",
            status_code=exc.response.status_code,
        ) from exc


def list_document_types(
    active_only: bool = True,
    bearer_token: str | None = None,
) -> list[dict[str, Any]]:
    """GET /api/document-types/active (or /api/document-types for all including inactive).

    Returns a list of document type objects with fields: id, code, name, description, is_active.
    """
    logger.info("list_document_types: active_only=%s", active_only)
    endpoint = "/api/document-types/active" if active_only else "/api/document-types"
    try:
        with _make_client(bearer_token) as client:
            r = client.get(endpoint)
        r.raise_for_status()
        return r.json()
    except httpx.ConnectError as exc:
        logger.error("list_document_types: cannot connect to DMS Engine")
        raise DmsApiError(
            f"Cannot connect to DMS Engine at {DMS_ENGINE_URL}."
        ) from exc
    except httpx.HTTPStatusError as exc:
        logger.error("list_document_types: HTTP %d", exc.response.status_code)
        raise DmsApiError(
            f"DMS Engine returned HTTP {exc.response.status_code}: {exc.response.text}",
            status_code=exc.response.status_code,
        ) from exc
