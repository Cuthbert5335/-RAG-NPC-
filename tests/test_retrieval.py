import json
from types import SimpleNamespace
from unittest.mock import Mock

import pytest

from app import retrieval
from scripts.build_index import build_index


MODEL = "BAAI/bge-small-zh-v1.5"
FACT = {
    "id": "kb_001",
    "category": "map",
    "npcId": "quartermaster",
    "location": "base_a",
    "text": "A区仓库设有补给点。",
    "source": "测试资料",
}


@pytest.fixture
def local_store(monkeypatch):
    model, db = Mock(), Mock()
    model.encode.return_value = [[0.6, 0.8]]
    db.get_collection.return_value.metadata = {"embedding_model": MODEL}
    monkeypatch.setattr(retrieval, "open_database", lambda path: db)
    monkeypatch.setattr(retrieval, "load_model", lambda name: model)
    return model, db


def test_search_scopes_results_and_converts_distances(local_store):
    model, db = local_store
    collection = db.get_collection.return_value
    collection.query.return_value = {
        "ids": [["kb_001", "kb_002"]],
        "documents": [["A区仓库设有补给点。", "食堂在广场东侧。"]],
        "distances": [[0.125, 0.5]],
    }
    hits = retrieval.Retriever(MODEL, "db").search("A区哪里补给？", "quartermaster")
    assert hits == [
        {"id": "kb_001", "text": "A区仓库设有补给点。", "score": 0.875},
        {"id": "kb_002", "text": "食堂在广场东侧。", "score": 0.5},
    ]
    query = collection.query.call_args.kwargs
    assert query["where"] == {"npcId": "quartermaster"}
    assert query["n_results"] == 3
    assert query["query_embeddings"] == model.encode.return_value
    assert model.encode.call_args.args[0] == [retrieval.BGE_QUERY_PREFIX + "A区哪里补给？"]


def test_no_data_for_this_npc(local_store):
    _, db = local_store
    db.get_collection.return_value.query.return_value = {
        "ids": [[]], "documents": [[]], "distances": [[]]
    }
    assert retrieval.Retriever(MODEL, "db").search("食堂在哪？", "guide") == []


def test_rebuild_keeps_other_collections_and_stores_source(tmp_path, local_store):
    model, db = local_store
    db.list_collections.return_value = [
        SimpleNamespace(name="other"), SimpleNamespace(name=retrieval.COLLECTION)
    ]
    path = tmp_path / "knowledge.jsonl"
    path.write_text(json.dumps(FACT), encoding="utf-8")
    assert build_index(path, MODEL, tmp_path) == 1
    db.delete_collection.assert_called_once_with(name=retrieval.COLLECTION)
    model.encode.assert_called_once_with([FACT["text"]], normalize_embeddings=True)
    kwargs = db.create_collection.return_value.add.call_args.kwargs
    assert kwargs["metadatas"][0]["source"] == FACT["source"]
    assert kwargs["metadatas"][0]["npcId"] == FACT["npcId"]


@pytest.mark.parametrize("rows", [[], [FACT, FACT], [{**FACT, "text": " "}]])
def test_bad_data_cannot_erase_index(tmp_path, local_store, rows):
    _, db = local_store
    path = tmp_path / "knowledge.jsonl"
    path.write_text("\n".join(map(json.dumps, rows)), encoding="utf-8")
    with pytest.raises(ValueError):
        build_index(path, MODEL, tmp_path)
    db.delete_collection.assert_not_called()


def test_model_change_requires_rebuild(local_store):
    with pytest.raises(ValueError, match="重新运行"):
        retrieval.Retriever("different-model", "db")
