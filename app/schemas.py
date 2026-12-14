from typing import Annotated, Literal
from uuid import UUID

from pydantic import BaseModel, Field, StringConstraints


Text = Annotated[str, StringConstraints(strip_whitespace=True, min_length=1)]
NonNegativeCount = Annotated[int, Field(strict=True, ge=0)]


class Health(BaseModel):
    status: Literal["ok"]


class ActionResult(BaseModel):
    requestId: UUID
    status: Literal["success", "failed"]
    reason: Text


class GameContext(BaseModel):
    hp: NonNegativeCount
    ammo: NonNegativeCount
    location: Text
    npcAmmoStock: NonNegativeCount
    lastActionResult: ActionResult | None = None


class ChatRequest(BaseModel):
    requestId: UUID
    sessionId: Text
    npcId: Text
    playerId: Text
    question: Annotated[str, StringConstraints(strip_whitespace=True, min_length=1, max_length=500)]
    context: GameContext


class GiveItem(BaseModel):
    type: Literal["give_item"]
    item: Literal["ammo"]
    count: int = Field(strict=True, ge=1, le=6)


class ChatResponse(BaseModel):
    requestId: UUID
    answer: Text
    actions: list[GiveItem] = Field(max_length=1)
    sources: list[Text]
    costMs: NonNegativeCount


class ErrorDetail(BaseModel):
    code: Literal["INVALID_REQUEST", "NPC_NOT_FOUND", "TIMEOUT", "MODEL_UNAVAILABLE", "INVALID_MODEL_OUTPUT"]
    message: Text


class ErrorResponse(BaseModel):
    requestId: UUID | None
    error: ErrorDetail
