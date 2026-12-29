import asyncio
from unittest.mock import MagicMock, patch
import numpy as np
import pytest
from fastapi.testclient import TestClient

from app.engine.embedder import FastEmbedder
from app.main import app
from app.vector_db.qdrant_client import generate_point_id
from app.worker.kafka_consumer import process_event, RemoteEmbedderClient


class DummyModel:
    def __init__(self):
        self.calls = []

    def embed(self, texts, batch_size=32):
        self.calls.append(list(texts))
        for _ in texts:
            yield np.ones(1024, dtype=np.float32) * 0.25


class FakeEmbedder:
    def __init__(self):
        self.queries = []
        self.documents = []

    def embed_query(self, query: str):
        self.queries.append(query)
        return [0.1] * 1024

    def embed_documents(self, docs, batch_size=32):
        self.documents.extend(docs)
        return [[0.2] * 1024 for _ in docs]


def test_fast_embedder_applies_e5_prefixes_and_handles_empty():
    emb = FastEmbedder(model_name="intfloat/multilingual-e5-large")
    dummy = DummyModel()
    emb._model = dummy

    zero = emb.embed_query("   ")
    assert len(zero) == 1024 and all(v == 0.0 for v in zero)

    qvec = emb.embed_query("PRN231 ASP.NET Core")
    assert len(qvec) == 1024
    assert dummy.calls[0] == ["query: PRN231 ASP.NET Core"]

    assert emb.embed_documents([]) == []
    dvecs = emb.embed_documents(["Structured Notes", ""])
    assert len(dvecs) == 2
    assert dummy.calls[1] == ["passage: Structured Notes", "passage:  "]


def test_generate_point_id_is_deterministic_and_distinct():
    p1 = generate_point_id("ARTICLE", 101)
    p2 = generate_point_id("ARTICLE", "101")
    p3 = generate_point_id("QUESTION", 101)
    assert p1 == p2
    assert p1 != p3


def test_health_endpoint_healthy_and_degraded():
    mock_qdrant = MagicMock()
    mock_qdrant.client.get_collections.return_value = []
    with patch("app.api.routes.health.get_qdrant_service", return_value=mock_qdrant):
        client = TestClient(app)
        resp = client.get("/api/ai/health")
        assert resp.status_code == 200
        body = resp.json()
        assert body["status"] == "healthy"
        assert body["model"] == "intfloat/multilingual-e5-large"
        assert body["dimension"] == 1024

    mock_qdrant.client.get_collections.side_effect = RuntimeError("connection refused")
    with patch("app.api.routes.health.get_qdrant_service", return_value=mock_qdrant):
        client = TestClient(app)
        resp = client.get("/health")
        assert resp.status_code == 200
        assert resp.json()["status"] == "degraded"


def test_internal_embed_endpoint_query_and_document():
    fake = FakeEmbedder()
    with patch("app.api.routes.embed.get_embedder", return_value=fake):
        client = TestClient(app)
        r1 = client.post("/internal/embed", json={"text": "hello", "mode": "query"})
        assert r1.status_code == 200
        assert r1.json()["dimension"] == 1024
        assert fake.queries == ["hello"]

        r2 = client.post("/internal/embed", json={"text": "doc text", "mode": "document"})
        assert r2.status_code == 200
        assert r2.json()["dimension"] == 1024
        assert fake.documents == ["doc text"]


def test_semantic_search_endpoints_global_users_and_courses():
    fake_emb = FakeEmbedder()
    mock_qdrant = MagicMock()
    mock_qdrant.search.return_value = [
        {"entity_type": "ARTICLE", "entity_id": 10, "title": "Clean Architecture", "score": 0.89}
    ]
    with patch("app.api.routes.search.get_embedder", return_value=fake_emb), patch(
        "app.api.routes.search.get_qdrant_service", return_value=mock_qdrant
    ):
        client = TestClient(app)
        r_global = client.post("/api/ai/search", json={"query": "Clean Architecture", "limit": 5})
        assert r_global.status_code == 200
        assert r_global.json()["total"] == 1

        r_users = client.post("/api/ai/search/users", json={"query": "SE181207", "campus_id": 4})
        assert r_users.status_code == 200
        assert mock_qdrant.search.call_args.kwargs["entity_types"] == ["USER"]

        r_courses = client.post("/api/ai/search/courses", json={"query": "PRN231"})
        assert r_courses.status_code == 200
        assert mock_qdrant.search.call_args.kwargs["entity_types"] == ["COURSE"]


def test_personalized_recommendations_endpoint_with_fallback():
    fake_emb = FakeEmbedder()
    mock_qdrant = MagicMock()
    mock_qdrant.search.side_effect = [
        [{"entity_type": "ARTICLE", "entity_id": 1, "title": "Local SE Guide", "score": 0.85}],
        [
            {"entity_type": "ARTICLE", "entity_id": 1, "title": "Local SE Guide", "score": 0.85},
            {"entity_type": "WORKFLOW", "entity_id": 7, "title": "Capstone Workflow", "score": 0.78},
        ],
    ]
    with patch("app.api.routes.search.get_embedder", return_value=fake_emb), patch(
        "app.api.routes.search.get_qdrant_service", return_value=mock_qdrant
    ):
        client = TestClient(app)
        resp = client.post(
            "/api/ai/recommendations",
            json={
                "user_id": 42,
                "campus_id": 4,
                "major_id": 1,
                "major_name": "Software Engineering",
                "course_codes": ["SEP490", "SWP391"],
                "interest_keywords": ["microservices", "clean architecture"],
                "limit": 5,
            },
        )
        assert resp.status_code == 200
        data = resp.json()
        assert data["total"] == 2
        assert {item["entity_type"] for item in data["results"]} == {"ARTICLE", "WORKFLOW"}
        assert "Software Engineering" in data["query"]


@pytest.mark.parametrize(
    "table,entity_type,data",
    [
        ("Articles", "ARTICLE", {"Status": "PUBLISHED", "Title": "T1", "Summary": "S1", "Content": "C1", "AuthorUserId": 1}),
        ("Questions", "QUESTION", {"Status": "OPEN", "Title": "Q1", "Body": "B1", "CourseId": 5, "AuthorUserId": 2}),
        ("StudyMaterials", "STUDY_MATERIAL", {"Status": "PUBLISHED", "Title": "M1", "Description": "D1", "CourseId": 5, "MaterialType": "PDF"}),
        ("Course", "COURSE", {"IsActive": True, "CourseCode": "SWP391", "CourseName": "SE Project", "Description": "Desc"}),
        ("UserProfiles", "USER", {"ProfileVisibility": "PUBLIC", "FullName": "Nguyen Van A", "DisplayName": "A", "Bio": "Bio"}),
        ("Workflows", "WORKFLOW", {"Status": "PUBLISHED", "Title": "W1", "Description": "Steps", "CourseId": 5, "AuthorUserId": 3}),
    ],
)
def test_kafka_process_event_indexes_and_uses_document_mode(table, entity_type, data):
    fake_emb = FakeEmbedder()
    mock_qdrant = MagicMock()
    asyncio.run(process_event({"table": table, "key": "99", "deleted": False, "data": data}, fake_emb, mock_qdrant))
    mock_qdrant.upsert_entity.assert_called_once()
    assert mock_qdrant.upsert_entity.call_args.kwargs["entity_type"] == entity_type
    assert len(fake_emb.documents) >= 1
    assert len(fake_emb.queries) == 0
    if entity_type != "USER":
        mock_qdrant.upsert_rag_chunks.assert_called_once()
        assert mock_qdrant.upsert_rag_chunks.call_args.kwargs["entity_type"] == entity_type


def test_kafka_process_event_handles_deletes_and_unpublished():
    fake_emb = FakeEmbedder()
    mock_qdrant = MagicMock()
    asyncio.run(process_event({"table": "Workflows", "key": "7", "deleted": True, "data": {}}, fake_emb, mock_qdrant))
    mock_qdrant.delete_entity.assert_called_with("WORKFLOW", "7")

    mock_qdrant.reset_mock()
    asyncio.run(process_event({"table": "Articles", "key": "8", "deleted": False, "data": {"Status": "DRAFT"}}, fake_emb, mock_qdrant))
    mock_qdrant.delete_entity.assert_called_with("ARTICLE", "8")


def test_remote_embedder_client_empty_returns_zero_vector():
    client = RemoteEmbedderClient("http://localhost:8000")
    try:
        vec = client.embed_document("   ")
        assert len(vec) == 1024
        assert all(v == 0.0 for v in vec)
    finally:
        client.close()


def test_qdrant_service_ensure_upsert_delete_and_search():
    from app.vector_db.qdrant_client import QdrantService

    mock_client = MagicMock()
    mock_collections = MagicMock()
    mock_collections.collections = []
    mock_client.get_collections.return_value = mock_collections

    mock_hit = MagicMock()
    mock_hit.id = "p-1"
    mock_hit.score = 0.91
    mock_hit.payload = {"entity_type": "ARTICLE", "entity_id": 10, "title": "Clean Architecture"}
    mock_query_res = MagicMock()
    mock_query_res.points = [mock_hit]
    mock_client.query_points.return_value = mock_query_res

    with patch("app.vector_db.qdrant_client.QdrantClient", return_value=mock_client):
        svc = QdrantService()
        svc.ensure_collection()
        mock_client.create_collection.assert_called_once()
        assert mock_client.create_payload_index.call_count >= 5

        svc.upsert_entity("ARTICLE", 10, [0.1] * 1024, {"title": "Clean Architecture"})
        mock_client.upsert.assert_called_once()

        svc.upsert_batch([])
        svc.delete_entity("ARTICLE", 10)
        mock_client.delete.assert_called_once()

        hits = svc.search(
            query_vector=[0.1] * 1024,
            entity_types=["ARTICLE"],
            campus_id=4,
            major_id=1,
            course_id=12,
            status_filter=["PUBLISHED"],
            limit=5,
            score_threshold=0.2,
        )
        assert len(hits) == 1
        assert hits[0]["entity_id"] == 10
        assert hits[0]["score"] == 0.91


def test_chunk_text_splits_long_content_with_header_and_overlap():
    from app.engine.chunker import chunk_text

    body = "\n\n".join([f"Đoạn văn số {i} chứa kiến thức chi tiết về môn SWP391 tại FPT." * 5 for i in range(6)])
    chunks = chunk_text(body, header="Bài viết: Hướng dẫn SWP391", chunk_size=400, chunk_overlap=60)
    assert len(chunks) >= 2
    assert all(c.startswith("Bài viết: Hướng dẫn SWP391") for c in chunks)


def test_rag_chat_and_stream_endpoints_with_mocked_deepseek():
    from app.engine.rag_pipeline import RAGPipeline

    class FakeLLM:
        model = "deepseek-v4.1-flash"
        is_configured = True

        async def chat_completion(self, messages, temperature=None, max_tokens=None):
            if "viết lại" in messages[0]["content"].lower():
                return "Tài liệu môn SWP391"
            return "Môn SWP391 là đồ án phát triển phần mềm [1]."

        async def stream_chat_completion(self, messages, temperature=None, max_tokens=None):
            for tok in ["Môn SWP391 ", "là đồ án [1]."]:
                yield tok

    fake_emb = FakeEmbedder()
    mock_qdrant = MagicMock()
    mock_qdrant.search_rag_chunks.return_value = [
        {
            "entity_type": "COURSE",
            "entity_id": 101,
            "title": "SWP391 - Application Development Project",
            "course_code": "SWP391",
            "chunk_text": "Môn học SWP391 giúp sinh viên xây dựng ứng dụng thực tế theo nhóm.",
            "score": 0.88,
            "point_id": "chunk-1",
        }
    ]
    pipeline = RAGPipeline(embedder=fake_emb, qdrant=mock_qdrant, llm=FakeLLM())

    with patch("app.api.routes.chat.get_rag_pipeline", return_value=pipeline), patch(
        "app.api.routes.chat.get_llm_client", return_value=FakeLLM()
    ):
        client = TestClient(app)

        r_status = client.get("/api/ai/chat/status")
        assert r_status.status_code == 200
        assert r_status.json()["configured"] is True
        assert r_status.json()["model"] == "deepseek-v4.1-flash"

        r_chat = client.post(
            "/api/ai/chat",
            json={
                "message": "Môn SWP391 học gì?",
                "history": [{"role": "user", "content": "Chào bạn"}],
            },
        )
        assert r_chat.status_code == 200
        body = r_chat.json()
        assert "SWP391" in body["answer"]
        assert len(body["citations"]) == 1
        assert body["citations"][0]["course_code"] == "SWP391"
        assert body["model"] == "deepseek-v4.1-flash"

        r_stream = client.post(
            "/api/ai/chat/stream",
            json={"message": "Môn SWP391 học gì?"},
        )
        assert r_stream.status_code == 200
        assert "text/event-stream" in r_stream.headers["content-type"]
        text = r_stream.text
        assert '"type": "meta"' in text
        assert '"type": "token"' in text
        assert '"type": "done"' in text


def test_rag_chat_returns_503_when_deepseek_key_missing():
    from app.engine.llm_client import DeepSeekClient
    from app.engine.rag_pipeline import RAGPipeline

    fake_emb = FakeEmbedder()
    mock_qdrant = MagicMock()
    mock_qdrant.search_rag_chunks.return_value = []
    unconfigured_llm = DeepSeekClient(api_key="", base_url="https://api.deepseek.com", model="deepseek-v4.1-flash")
    pipeline = RAGPipeline(embedder=fake_emb, qdrant=mock_qdrant, llm=unconfigured_llm)

    with patch("app.api.routes.chat.get_rag_pipeline", return_value=pipeline):
        client = TestClient(app)
        resp = client.post("/api/ai/chat", json={"message": "Test"})
        assert resp.status_code == 503

