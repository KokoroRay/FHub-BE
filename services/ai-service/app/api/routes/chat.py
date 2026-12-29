import logging
from typing import Any, Dict, List, Literal, Optional
from fastapi import APIRouter, BackgroundTasks, HTTPException
from fastapi.responses import StreamingResponse
from pydantic import BaseModel, Field
from app.core.config import settings
from app.engine.llm_client import DeepSeekAPIError, DeepSeekConfigError, get_llm_client
from app.engine.rag_pipeline import get_rag_pipeline

logger = logging.getLogger("ai_service.api.chat")
router = APIRouter(prefix="/api/ai/chat", tags=["AI RAG Chatbox"])


class ChatHistoryItem(BaseModel):
    role: Literal["user", "assistant"]
    content: str = Field(..., min_length=1, max_length=4000)


class ChatRequest(BaseModel):
    message: str = Field(..., min_length=1, max_length=2000, description="Câu hỏi của người dùng")
    history: List[ChatHistoryItem] = Field(default_factory=list, max_length=20)
    entity_types: Optional[List[str]] = Field(
        default=None,
        description="Giới hạn loại nguồn: ['ARTICLE', 'QUESTION', 'STUDY_MATERIAL', 'COURSE', 'WORKFLOW']",
    )
    campus_id: Optional[int] = Field(default=None)
    major_id: Optional[int] = Field(default=None)
    course_id: Optional[int] = Field(default=None)
    top_k: int = Field(default=6, ge=1, le=12)


class CitationItem(BaseModel):
    index: int
    entity_type: str
    entity_id: Any
    title: str
    course_code: Optional[str] = None
    snippet: str = ""
    score: float = 0.0


class ChatResponse(BaseModel):
    answer: str
    citations: List[CitationItem]
    model: str
    rewritten_query: str


@router.get("/status")
async def get_chat_status():
    """Kiểm tra cấu hình LLM DeepSeek và trạng thái sẵn sàng của RAG Chatbox."""
    llm = get_llm_client()
    return {
        "configured": llm.is_configured,
        "model": llm.model,
        "rag_collection": settings.QDRANT_RAG_COLLECTION,
    }


@router.post("", response_model=ChatResponse)
async def rag_chat(request: ChatRequest):
    """Endpoint hỏi đáp RAG (non-streaming) dùng Qdrant + DeepSeek V4.1-Flash."""
    try:
        pipeline = get_rag_pipeline()
        result = await pipeline.answer(
            message=request.message,
            history=[h.model_dump() for h in request.history],
            entity_types=request.entity_types,
            campus_id=request.campus_id,
            major_id=request.major_id,
            course_id=request.course_id,
            top_k=request.top_k,
        )
        return ChatResponse(**result)
    except DeepSeekConfigError as exc:
        raise HTTPException(status_code=503, detail=str(exc))
    except DeepSeekAPIError as exc:
        raise HTTPException(status_code=502, detail=str(exc))
    except Exception as exc:
        logger.error("Error in rag_chat: %s", exc)
        raise HTTPException(status_code=500, detail="Lỗi nội bộ khi xử lý RAG chat.")


@router.post("/stream")
async def rag_chat_stream(request: ChatRequest):
    """Endpoint hỏi đáp RAG dạng SSE Streaming (trả từng token thời gian thực + trích dẫn nguồn)."""
    pipeline = get_rag_pipeline()
    generator = pipeline.stream_answer(
        message=request.message,
        history=[h.model_dump() for h in request.history],
        entity_types=request.entity_types,
        campus_id=request.campus_id,
        major_id=request.major_id,
        course_id=request.course_id,
        top_k=request.top_k,
    )
    return StreamingResponse(
        generator,
        media_type="text/event-stream",
        headers={
            "Cache-Control": "no-cache",
            "Connection": "keep-alive",
            "X-Accel-Buffering": "no",
        },
    )


@router.post("/admin/backfill-rag")
async def trigger_rag_backfill(background_tasks: BackgroundTasks):
    """Kích hoạt backfill toàn bộ chunks dữ liệu FHub vào collection RAG chạy nền."""
    from app.scripts.backfill import run_rag_backfill

    background_tasks.add_task(run_rag_backfill)
    return {
        "status": "started",
        "collection": settings.QDRANT_RAG_COLLECTION,
        "message": "RAG chunks backfill started in background. Check pod logs for progress.",
    }
