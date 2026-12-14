from time import perf_counter
from uuid import UUID

from fastapi import FastAPI, Request
from fastapi.exceptions import RequestValidationError
from fastapi.responses import JSONResponse

from .schemas import ChatRequest, ChatResponse, ErrorDetail, ErrorResponse, GiveItem, Health


app = FastAPI(title="NPC对话服务（mock）", version="0.1.0")


def error_response(status: int, request_id: UUID | None, detail: ErrorDetail) -> JSONResponse:
    body = ErrorResponse(requestId=request_id, error=detail)
    return JSONResponse(status_code=status, content=body.model_dump(mode="json"))


@app.exception_handler(RequestValidationError)
async def invalid_request(_: Request, exc: RequestValidationError) -> JSONResponse:
    raw_id = exc.body.get("requestId") if isinstance(exc.body, dict) else None
    try:
        request_id = UUID(raw_id) if isinstance(raw_id, str) else None
    except ValueError:
        request_id = None
    return error_response(
        422, request_id, ErrorDetail(code="INVALID_REQUEST", message="请求参数不符合协议")
    )


@app.get("/health")
async def health() -> Health:
    return Health(status="ok")


@app.post(
    "/chat",
    response_model=ChatResponse,
    responses={
        404: {"model": ErrorResponse, "description": "NPC未配置"},
        422: {"model": ErrorResponse, "description": "请求参数不符合协议"},
        504: {"model": ErrorResponse, "description": "模拟模型超时"},
    },
)
async def chat(body: ChatRequest) -> ChatResponse | JSONResponse:
    """仅用于Unity联调。固定问法见共享样例，不访问在线模型。"""
    start = perf_counter()
    if body.npcId != "quartermaster":
        return error_response(
            404, body.requestId, ErrorDetail(code="NPC_NOT_FOUND", message="未配置该NPC")
        )
    if body.question == "[mock:timeout]":
        return error_response(
            504, body.requestId, ErrorDetail(code="TIMEOUT", message="模型响应超时")
        )

    question = body.question.rstrip("？?。")
    stock = body.context.npcAmmoStock
    actions = []
    sources = []
    if question in {"A区哪里能找到补给", "A区哪里补给"}:
        answer = "A区仓库设有补给点。"
        sources = ["kb_001"]
    elif question == "军需官还有弹药吗":
        answer = f"还剩{stock}份弹药补给。"
    elif question == "给我一份弹药":
        if stock > 0:
            answer = "可以给你一份弹药补给。"
            actions = [GiveItem(type="give_item", item="ammo", count=1)]
        else:
            answer = "库存不足，无法发放补给。"
    else:
        answer = "这件事我暂时不清楚。"

    return ChatResponse(
        requestId=body.requestId,
        answer=answer,
        actions=actions,
        sources=sources,
        costMs=int((perf_counter() - start) * 1000),
    )
