from asyncio import to_thread
from time import perf_counter

from openai import AsyncOpenAI

from .config import Persona
from .llm import generate
from .retrieval import Retriever
from .schemas import ChatRequest, ChatResponse, GiveItem


def mock_answer(question: str, npc: Persona) -> tuple[str, list[str]]:
    if question in {"A区哪里能找到补给", "A区哪里补给"}:
        return "A区仓库设有补给点。", ["kb_001"]
    if question in {"你好", "教官好"}:
        return npc.greeting, []
    if question in {"你是谁", "你叫什么名字"}:
        return f"我是{npc.name}，{npc.role}", []
    if question in {"你喜欢干什么", "你有什么爱好"}:
        return f"我喜欢{'、'.join(npc.hobbies)}。", []
    if question in {"怎么打开对话面板", "怎么跟你说话"}:
        return npc.lesson, ["kb_016"]
    return npc.unknown, []


async def answer_chat(
    body: ChatRequest,
    npc: Persona,
    live: tuple[Retriever, AsyncOpenAI] | None,
) -> ChatResponse:
    start = perf_counter()
    question = body.question.rstrip("？?。")
    stock = body.context.npcAmmoStock
    actions = []
    sources = []

    # 保留已约定的本地库存查询和单份领取样例。模型无权生成游戏动作。
    if question == "军需官还有弹药吗":
        answer = f"还剩{stock}份弹药补给。"
    elif question == "给我一份弹药" and body.npcId == "quartermaster":
        if stock > 0:
            answer = "可以给你一份弹药补给。"
            actions = [GiveItem(type="give_item", item="ammo", count=1)]
        else:
            answer = "库存不足，无法发放补给。"
    elif live is None:
        answer, sources = mock_answer(question, npc)
    else:
        retriever, client = live
        hits = await to_thread(retriever.search, body.question, body.npcId)
        answer, sources = await generate(client, npc, body, hits)

    return ChatResponse(
        requestId=body.requestId,
        answer=answer,
        actions=actions,
        sources=sources,
        costMs=int((perf_counter() - start) * 1000),
    )
