"""通过SDK的内存传输层测试中转站协议，不访问外网。"""

import json
from unittest.mock import Mock

import httpx2
import pytest
from httpx import ASGITransport, AsyncClient
from openai import AsyncOpenAI

from app import main
from app.config import ROOT, npcs, settings


pytestmark = pytest.mark.anyio
REQUEST = json.loads((ROOT / "contracts/examples/knowledge.request.json").read_text("utf-8"))
FACT = {"id": "kb_001", "text": "A区仓库设有补给点。"}
NPC = npcs["quartermaster"]


@pytest.fixture
def anyio_backend():
    return "asyncio"


def response_message(reply):
    return httpx2.Response(200, json={
        "id": "resp_demo",
        "object": "response",
        "status": "completed",
        "model": "relay-model",
        "created_at": 1,
        "output": [{
            "id": "msg_demo", "type": "message", "role": "assistant", "status": "completed",
            "content": [{"type": "output_text", "text": json.dumps(reply), "annotations": []}],
        }],
    })


@pytest.fixture
async def relay(monkeypatch, tmp_path):
    upstream = Mock()
    retriever = Mock()
    retriever.search.return_value = [{**FACT, "score": 0.7}]
    monkeypatch.setattr(main, "Retriever", lambda *args: retriever)
    monkeypatch.setattr(settings, "chroma_path", tmp_path)
    monkeypatch.setattr(settings, "mode", "live")
    monkeypatch.setattr(settings, "base_url", "https://relay.example.com/custom/v1")
    monkeypatch.setattr(settings, "model", "relay-model")
    monkeypatch.setitem(main.env, "OPENAI_API_KEY", "offline-test")
    monkeypatch.delenv("OPENAI_CUSTOM_HEADERS", raising=False)

    def offline_client(**kwargs):
        transport = httpx2.MockTransport(upstream)
        return AsyncOpenAI(**kwargs, http_client=httpx2.AsyncClient(transport=transport))

    monkeypatch.setattr(main, "AsyncOpenAI", offline_client)
    async with main.app.router.lifespan_context(main.app):
        async with AsyncClient(transport=ASGITransport(app=main.app), base_url="http://test") as api:
            yield api, upstream


async def test_relay_receives_persona_and_retrieved_facts(relay, monkeypatch):
    api, upstream = relay
    npc = NPC.model_copy(update={"style": "语气温和", "hobbies": ["种花"]})
    monkeypatch.setitem(npcs, "quartermaster", npc)
    upstream.return_value = response_message({
        "kind": "knowledge", "answer": "去A区仓库。", "sources": ["kb_001", "kb_001"]
    })
    response = await api.post("/chat", json=REQUEST)
    assert response.status_code == 200
    assert response.json()["sources"] == ["kb_001"]
    assert response.json()["actions"] == []
    assert response.json()["answer"] == "去A区仓库。"
    request = upstream.call_args.args[0]
    assert str(request.url) == "https://relay.example.com/custom/v1/responses"
    assert request.headers["authorization"] == "Bearer offline-test"
    sent = json.loads(request.content)
    assert sent["model"] == "relay-model" and sent["store"] is False
    assert "语气温和" in sent["instructions"] and "种花" in sent["instructions"]
    assert npc.teaching in sent["instructions"]
    assert json.loads(sent["input"]) == {
        "question": REQUEST["question"], "state": REQUEST["context"], "facts": [FACT]
    }


@pytest.mark.parametrize("kind, sources", [
    ("knowledge", []), ("knowledge", ["kb_001", "kb_999"]), ("unknown", []),
])
async def test_missing_evidence_uses_persona_fallback(relay, kind, sources):
    api, upstream = relay
    upstream.return_value = response_message({"kind": kind, "answer": "无依据", "sources": sources})
    response = await api.post("/chat", json={**REQUEST, "question": "背包按哪个键打开？"})
    result = response.json()
    assert result["answer"] == NPC.unknown
    assert result["sources"] == result["actions"] == []


async def test_unrelated_facts_not_cited_for_personal_questions(relay):
    api, upstream = relay
    upstream.return_value = response_message({
        "kind": "persona", "answer": "我收集旧明信片。", "sources": ["kb_001"]
    })
    result = (await api.post("/chat", json={**REQUEST, "question": "你有什么爱好？"})).json()
    assert result["answer"] == "我收集旧明信片。"
    assert result["sources"] == result["actions"] == []


@pytest.mark.parametrize("failure, status, code", [
    ("extra_action", 502, "INVALID_MODEL_OUTPUT"),
    ("invalid_text", 502, "INVALID_MODEL_OUTPUT"),
    ("html", 502, "INVALID_MODEL_OUTPUT"),
    ("broken_json", 502, "INVALID_MODEL_OUTPUT"),
    ("unavailable", 502, "MODEL_UNAVAILABLE"),
    ("timeout", 504, "TIMEOUT"),
])
async def test_relay_errors_end_the_request_without_actions(relay, failure, status, code):
    api, upstream = relay
    if failure == "timeout":
        upstream.side_effect = httpx2.ReadTimeout("timeout")
    elif failure == "unavailable":
        upstream.return_value = httpx2.Response(503, json={"error": {"message": "offline"}})
    elif failure == "invalid_text":
        upstream.return_value = response_message("不是回答对象")
    elif failure == "html":
        upstream.return_value = httpx2.Response(200, html="<html>服务暂停</html>")
    elif failure == "broken_json":
        upstream.return_value = httpx2.Response(200, content=b"{", headers={"Content-Type": "application/json"})
    else:
        upstream.return_value = response_message({
            "kind": "persona", "answer": "你好", "sources": [], "actions": [{"type": "other"}]
        })
    response = await api.post("/chat", json=REQUEST)
    assert response.status_code == status
    assert response.json()["requestId"] == REQUEST["requestId"]
    assert response.json()["error"]["code"] == code
    assert "actions" not in response.json()
    assert upstream.call_count == 1
