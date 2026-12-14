import json
from pathlib import Path
from typing import Literal

from dotenv import dotenv_values
from pydantic import BaseModel, Field


ROOT = Path(__file__).resolve().parents[1]
env = dotenv_values(ROOT / ".env", encoding="utf-8-sig", interpolate=False)
LOCAL_BGE = ROOT / "models" / "bge-small-zh-v1.5"


class Settings(BaseModel):
    mode: Literal["mock", "live"]
    base_url: str
    model: str
    llm_timeout: float = Field(gt=0)
    chat_timeout: float = Field(gt=0)
    embedding_model: str
    chroma_path: Path
    knowledge_path: Path = ROOT / "data" / "knowledge.jsonl"


settings = Settings(
    mode=env.get("LLM_MODE", "mock"),
    base_url=env.get("OPENAI_BASE_URL", "").rstrip("/"),
    model=env.get("LLM_MODEL", ""),
    llm_timeout=env.get("LLM_TIMEOUT_SECONDS", "15"),
    chat_timeout=env.get("CHAT_TIMEOUT_SECONDS", "20"),
    embedding_model=env.get(
        "EMBEDDING_MODEL", str(LOCAL_BGE) if LOCAL_BGE.is_dir() else "BAAI/bge-small-zh-v1.5"
    ),
    chroma_path=ROOT / env.get("CHROMA_PATH", "data/chroma"),
)


class Persona(BaseModel):
    name: str
    role: str
    style: str
    teaching: str
    hobbies: list[str]
    greeting: str
    lesson: str
    unknown: str


profiles = json.loads((ROOT / "config" / "npcs.json").read_text(encoding="utf-8-sig"))
npcs = {key: Persona.model_validate(profile) for key, profile in profiles.items()}
