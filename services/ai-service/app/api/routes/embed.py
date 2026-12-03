from typing import List, Literal
from fastapi import APIRouter
from pydantic import BaseModel, Field
from app.engine.embedder import get_embedder

router = APIRouter(prefix="/internal", tags=["Internal Embedding"])


class EmbedRequest(BaseModel):
    text: str = Field(..., description="Văn bản cần tạo vector embedding")
    mode: Literal["query", "document"] = Field(
        default="query",
        description="Chế độ tiền tố E5: query hoặc document",
    )


class EmbedResponse(BaseModel):
    vector: List[float]
    dimension: int


# Endpoint nội bộ phục vụ ai-pipeline-worker gọi lấy vector (tránh load trùng model 2.2GB)
@router.post("/embed", response_model=EmbedResponse)
def create_embedding(request: EmbedRequest) -> EmbedResponse:
    embedder = get_embedder()
    if request.mode == "document":
        vectors = embedder.embed_documents([request.text])
        vector = vectors[0] if vectors else [0.0] * 1024
    else:
        vector = embedder.embed_query(request.text)
    return EmbedResponse(vector=vector, dimension=len(vector))
