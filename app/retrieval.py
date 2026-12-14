from pathlib import Path


COLLECTION = "npc_knowledge"
BGE_QUERY_PREFIX = "为这个句子生成表示以用于检索相关文章："


def open_database(db_path: str | Path):
    import chromadb

    return chromadb.PersistentClient(path=str(db_path))


def load_model(model_name: str):
    from sentence_transformers import SentenceTransformer

    return SentenceTransformer(model_name, device="cpu")


class Retriever:
    def __init__(self, model_name: str, db_path: str | Path):
        self.collection = open_database(db_path).get_collection(
            name=COLLECTION, embedding_function=None
        )
        if self.collection.metadata["embedding_model"] != model_name:
            raise ValueError("向量模型已变更，请重新运行python -m scripts.build_index")
        self.model = load_model(model_name)
        self.prefix = BGE_QUERY_PREFIX if "bge-small-zh" in model_name.lower() else ""

    def search(self, question: str, npc_id: str) -> list[dict]:
        vector = self.model.encode([self.prefix + question.strip()], normalize_embeddings=True)
        results = self.collection.query(
            query_embeddings=vector,
            where={"npcId": npc_id},
            n_results=3,
            include=["documents", "distances"],
        )
        return [
            {"id": fact_id, "text": text, "score": 1.0 - distance}
            for fact_id, text, distance in zip(
                results["ids"][0], results["documents"][0], results["distances"][0]
            )
        ]
