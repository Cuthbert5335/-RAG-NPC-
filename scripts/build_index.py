"""从项目根目录运行：python -m scripts.build_index。"""

from pathlib import Path

from pydantic import BaseModel, ConfigDict

from app import retrieval


class Fact(BaseModel):
    model_config = ConfigDict(str_strip_whitespace=True, str_min_length=1)

    id: str
    category: str
    npcId: str
    location: str
    text: str
    source: str


def build_index(knowledge_path: Path, model_name: str, db_path: str | Path) -> int:
    lines = knowledge_path.read_text(encoding="utf-8-sig").splitlines()
    facts = [Fact.model_validate_json(line) for line in lines if line.strip()]
    ids = [fact.id for fact in facts]
    if not facts or len(set(ids)) != len(ids):
        raise ValueError("知识库不能为空，且每条知识的id必须唯一")

    texts = [fact.text for fact in facts]
    model = retrieval.load_model(model_name)
    vectors = model.encode(texts, normalize_embeddings=True)

    # 资料和向量准备好后再替换本项目的集合，清除已从JSONL删除的条目。
    db = retrieval.open_database(db_path)
    if any(item.name == retrieval.COLLECTION for item in db.list_collections()):
        db.delete_collection(name=retrieval.COLLECTION)
    collection = db.create_collection(
        name=retrieval.COLLECTION,
        embedding_function=None,
        metadata={"embedding_model": model_name},
        configuration={"hnsw": {"space": "cosine"}},
    )
    collection.add(
        ids=ids,
        documents=texts,
        embeddings=vectors,
        metadatas=[fact.model_dump(exclude={"id", "text"}) for fact in facts],
    )
    return len(facts)


if __name__ == "__main__":
    from app.config import settings

    count = build_index(settings.knowledge_path, settings.embedding_model, settings.chroma_path)
    print(f"已索引{count}条知识：{settings.chroma_path}")
