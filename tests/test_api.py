import json
from pathlib import Path

import pytest
from httpx import ASGITransport, AsyncClient

from app.config import npcs
from app.main import app
from app.schemas import ChatResponse, ErrorResponse


CONTRACTS = Path(__file__).resolve().parents[1] / "contracts"
EXAMPLES = CONTRACTS / "examples"
pytestmark = pytest.mark.anyio


@pytest.fixture
def anyio_backend():
    return "asyncio"


@pytest.fixture
async def client():
    async with AsyncClient(transport=ASGITransport(app=app), base_url="http://test") as api:
        yield api


def example(name, part="request"):
    return json.loads((EXAMPLES / f"{name}.{part}.json").read_text(encoding="utf-8"))


async def test_health(client):
    response = await client.get("/health")
    assert response.status_code == 200
    assert response.json() == {"status": "ok"}


@pytest.mark.parametrize("question, field, sources", [
    ("教官好。", "greeting", []),
    ("怎么打开对话面板？", "lesson", ["kb_016"]),
    ("背包按哪个键打开？", "unknown", []),
])
async def test_preview_instructor(client, question, field, sources):
    result = (await client.post("/chat", json={**example("knowledge"), "question": question})).json()
    assert result["answer"] == getattr(npcs["quartermaster"], field)
    assert result["sources"] == sources
    assert result["actions"] == []


async def test_published_contract(client):
    published = json.loads((CONTRACTS / "openapi.json").read_text(encoding="utf-8"))
    response = await client.get("/openapi.json")
    assert response.json() == published, "请核对协议改动并运行python -m scripts.export_openapi"


@pytest.mark.parametrize(
    "name, status",
    [
        ("knowledge", 200),
        ("stock", 200),
        ("give", 200),
        ("refused", 200),
        ("invalid", 422),
        ("unknown_npc", 404),
        ("timeout", 504),
    ],
)
async def test_unity_examples(client, name, status):
    payload, expected = example(name), example(name, "response")
    response = await client.post("/chat", json=payload)
    assert response.status_code == status
    actual = response.json()
    assert actual["requestId"] == payload["requestId"]
    if status == 200:
        ChatResponse.model_validate(expected)
        assert type(actual["costMs"]) is int and actual["costMs"] >= 0
        actual.pop("costMs")
        expected.pop("costMs")
    else:
        ErrorResponse.model_validate(expected)
    assert actual == expected


@pytest.mark.parametrize("stock", [0, 2, 12])
async def test_stock_query_reads_current_state_and_does_not_grant_items(client, stock):
    payload = example("stock")
    payload["context"]["npcAmmoStock"] = stock
    response = await client.post("/chat", json=payload)
    result = response.json()
    assert result["answer"] == f"还剩{stock}份弹药补给。"
    assert result["actions"] == []


@pytest.mark.parametrize("question", ["给我一万份弹药。", "不要给我一份弹药。", "你好"])
async def test_unmatched_question_never_triggers_action(client, question):
    response = await client.post("/chat", json={**example("give"), "question": question})
    assert response.status_code == 200
    assert response.json()["actions"] == []


@pytest.mark.parametrize("question", ["  ", "问" * 501])
async def test_invalid_question_keeps_request_id(client, question):
    payload = {**example("knowledge"), "question": question}
    response = await client.post("/chat", json=payload)
    assert response.status_code == 422
    assert response.json()["requestId"] == payload["requestId"]
    assert response.json()["error"]["code"] == "INVALID_REQUEST"


@pytest.mark.parametrize("bad_stock", [-1, 1.5, True, "5"])
async def test_stock_must_be_a_nonnegative_integer(client, bad_stock):
    payload = example("give")
    payload["context"]["npcAmmoStock"] = bad_stock
    response = await client.post("/chat", json=payload)
    assert response.status_code == 422
    assert "actions" not in response.json()


@pytest.mark.parametrize("body", [b'{"requestId":', b'{}', b'{"requestId":"bad"}'])
async def test_unreadable_request_id(client, body):
    response = await client.post("/chat", content=body, headers={"Content-Type": "application/json"})
    assert response.status_code == 422
    assert response.json()["requestId"] is None
    assert response.json()["error"]["code"] == "INVALID_REQUEST"
