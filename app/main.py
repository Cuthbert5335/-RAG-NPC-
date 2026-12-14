import asyncio
from contextlib import asynccontextmanager
from uuid import UUID

from fastapi import FastAPI, Request
from fastapi.exceptions import RequestValidationError
from fastapi.responses import JSONResponse
from openai import APIError, APITimeoutError, AsyncOpenAI

from .chat import answer_chat
from .config import env, npcs, settings
from .llm import InvalidModelOutput
from .retrieval import Retriever
from .schemas import ChatRequest, ChatResponse, ErrorDetail, ErrorResponse, Health


@asynccontextmanager
async def lifespan(app: FastAPI):
    if settings.mode == "mock":
        yield
        return

    if not (settings.base_url and settings.model and env.get("OPENAI_API_KEY")):
        raise RuntimeError("请在项目.env填写OPENAI_BASE_URL、OPENAI_API_KEY和LLM_MODEL")
    if settings.base_url.endswith(("/chat/completions", "/responses")):
        raise RuntimeError("OPENAI_BASE_URL只填接口前缀，请去掉末尾的/chat/completions或/responses")
    if not settings.chroma_path.is_dir():
        raise RuntimeError("请先运行python -m scripts.build_index建立本地知识库")
    retriever = Retriever(settings.embedding_model, settings.chroma_path)
    async with AsyncOpenAI(
        api_key=env["OPENAI_API_KEY"],
        base_url=settings.base_url,
        timeout=settings.llm_timeout,
        max_retries=0,
    ) as client:
        app.state.live = (retriever, client)
        try:
            yield
        finally:
            app.state.live = None


app = FastAPI(title="NPC对话服务", version="0.2.0", lifespan=lifespan)
app.state.live = None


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
        502: {"model": ErrorResponse, "description": "模型调用失败或响应无效"},
        504: {"model": ErrorResponse, "description": "模型响应超时"},
    },
)
async def chat(body: ChatRequest) -> ChatResponse | JSONResponse:
    """使用模拟问答或本地检索加OpenAI兼容接口生成，模式由服务端配置。"""
    npc = npcs.get(body.npcId)
    if npc is None:
        return error_response(
            404, body.requestId, ErrorDetail(code="NPC_NOT_FOUND", message="未配置该NPC")
        )
    try:
        if app.state.live is None and body.question == "[mock:timeout]":
            raise TimeoutError
        async with asyncio.timeout(settings.chat_timeout):
            return await answer_chat(body, npc, app.state.live)
    except (TimeoutError, APITimeoutError):
        return error_response(
            504, body.requestId, ErrorDetail(code="TIMEOUT", message="模型响应超时")
        )
    except InvalidModelOutput:
        return error_response(
            502, body.requestId, ErrorDetail(code="INVALID_MODEL_OUTPUT", message="模型回答格式无效")
        )
    except APIError:
        return error_response(
            502, body.requestId, ErrorDetail(code="MODEL_UNAVAILABLE", message="模型服务暂不可用")
        )
