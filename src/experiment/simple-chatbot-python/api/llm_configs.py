from __future__ import annotations

from typing import Any

from fastapi import APIRouter, HTTPException
from pydantic import BaseModel

import db

router = APIRouter(tags=["llm-configs"])


class LlmConfigCreate(BaseModel):
    name: str
    base_url: str
    api_key: str
    model_name: str


class LlmConfigUpdate(BaseModel):
    name: str | None = None
    base_url: str | None = None
    api_key: str | None = None
    model_name: str | None = None


@router.post("/llm-configs", status_code=201)
async def create_llm_config(body: LlmConfigCreate) -> dict[str, Any]:
    return await db.create_llm_config(
        name=body.name,
        base_url=body.base_url,
        api_key=body.api_key,
        model_name=body.model_name,
    )


@router.get("/llm-configs")
async def list_llm_configs() -> list[dict[str, Any]]:
    return await db.list_llm_configs()


@router.get("/llm-configs/{config_id}")
async def get_llm_config(config_id: str) -> dict[str, Any]:
    cfg = await db.get_llm_config(config_id)
    if cfg is None:
        raise HTTPException(status_code=404, detail="LLM config not found")
    return cfg


@router.put("/llm-configs/{config_id}")
async def update_llm_config(config_id: str, body: LlmConfigUpdate) -> dict[str, Any]:
    cfg = await db.update_llm_config(
        config_id,
        name=body.name,
        base_url=body.base_url,
        api_key=body.api_key,
        model_name=body.model_name,
    )
    if cfg is None:
        raise HTTPException(status_code=404, detail="LLM config not found")
    return cfg


@router.delete("/llm-configs/{config_id}", status_code=204)
async def delete_llm_config(config_id: str) -> None:
    cfg = await db.get_llm_config(config_id)
    if cfg is None:
        raise HTTPException(status_code=404, detail="LLM config not found")
    if cfg.get("is_active"):
        raise HTTPException(status_code=400, detail="Cannot delete the active config")
    await db.delete_llm_config(config_id)


@router.post("/llm-configs/{config_id}/activate")
async def activate_llm_config(config_id: str) -> dict[str, Any]:
    cfg = await db.get_llm_config(config_id)
    if cfg is None:
        raise HTTPException(status_code=404, detail="LLM config not found")
    result = await db.set_active_llm_config(config_id)
    return result  # type: ignore[return-value]
