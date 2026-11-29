import logging
from typing import Any, Dict, List, Optional
from fastapi import APIRouter, HTTPException, Query, BackgroundTasks
from pydantic import BaseModel, Field
from app.engine.embedder import get_embedder
from app.vector_db.qdrant_client import get_qdrant_service

# Logger và router cho nhóm API tìm kiếm ngữ nghĩa
logger = logging.getLogger("ai_service.api.search")
router = APIRouter(prefix="/api/ai/search", tags=["Semantic Search"])


# Schema request cho tìm kiếm ngữ nghĩa tổng hợp trên nhiều loại thực thể
class GlobalSearchRequest(BaseModel):
    query: str = Field(..., min_length=1, description="Natural language search query")
    entity_types: Optional[List[str]] = Field(
        default=None,
        description="Filter by types: ['COURSE', 'USER', 'ARTICLE', 'QUESTION', 'STUDY_MATERIAL']"
    )
    campus_id: Optional[int] = Field(default=None, description="Optional Campus ID filter")
    major_id: Optional[int] = Field(default=None, description="Optional Major ID filter")
    course_id: Optional[int] = Field(default=None, description="Optional Course ID filter")
    limit: int = Field(default=10, ge=1, le=50, description="Max results to return")
    score_threshold: float = Field(default=0.20, ge=0.0, le=1.0, description="Minimum cosine similarity")


# Schema request cho tìm kiếm chuyên biệt người dùng / sinh viên
class UserSearchRequest(BaseModel):
    query: str = Field(..., min_length=1, description="Search by name, student code, major or bio")
    campus_id: Optional[int] = None
    major_id: Optional[int] = None
    limit: int = Field(default=10, ge=1, le=50)
    score_threshold: float = Field(default=0.20, ge=0.0, le=1.0)


# Schema request cho tìm kiếm chuyên biệt môn học
class CourseSearchRequest(BaseModel):
    query: str = Field(..., min_length=1, description="Search course by code, subject name or description")
    campus_id: Optional[int] = None
    major_id: Optional[int] = None
    limit: int = Field(default=10, ge=1, le=50)
    score_threshold: float = Field(default=0.20, ge=0.0, le=1.0)


# Schema response chung cho tất cả API tìm kiếm
class SearchResponse(BaseModel):
    query: str
    total: int
    results: List[Dict[str, Any]]


# Endpoint tìm kiếm ngữ nghĩa tổng hợp (môn học, người dùng, bài viết, câu hỏi, tài liệu)
@router.post("", response_model=SearchResponse)
async def global_semantic_search(request: GlobalSearchRequest):
    try:
        # Lấy singleton Embedder và Qdrant client
        embedder = get_embedder()
        qdrant = get_qdrant_service()

        # Bước 1: Chuyển câu truy vấn ngôn ngữ tự nhiên sang Vector Embedding
        query_vector = embedder.embed_query(request.query)

        # Bước 2: Chỉ cho phép các bản ghi đang hoạt động / đã xuất bản
        valid_statuses = ["ACTIVE", "PUBLISHED", "OPEN"]

        # Bước 3: Truy vấn Vector kèm bộ lọc Payload và ngưỡng tương đồng Cosine trên Qdrant
        results = qdrant.search(
            query_vector=query_vector,
            entity_types=request.entity_types,
            campus_id=request.campus_id,
            major_id=request.major_id,
            course_id=request.course_id,
            status_filter=valid_statuses,
            limit=request.limit,
            score_threshold=request.score_threshold,
        )

        return SearchResponse(
            query=request.query,
            total=len(results),
            results=results,
        )
    except Exception as e:
        logger.error("Error in global_semantic_search: %s", e)
        raise HTTPException(status_code=500, detail=str(e))


# Endpoint tìm kiếm ngữ nghĩa chuyên biệt cho người dùng / sinh viên
@router.post("/users", response_model=SearchResponse)
async def search_users(request: UserSearchRequest):
    try:
        embedder = get_embedder()
        qdrant = get_qdrant_service()

        # Tạo Vector Embedding cho truy vấn và lọc riêng thực thể USER đang ACTIVE
        query_vector = embedder.embed_query(request.query)

        results = qdrant.search(
            query_vector=query_vector,
            entity_types=["USER"],
            campus_id=request.campus_id,
            major_id=request.major_id,
            status_filter=["ACTIVE"],
            limit=request.limit,
            score_threshold=request.score_threshold,
        )

        return SearchResponse(
            query=request.query,
            total=len(results),
            results=results,
        )
    except Exception as e:
        logger.error("Error in search_users: %s", e)
        raise HTTPException(status_code=500, detail=str(e))


# Endpoint tìm kiếm ngữ nghĩa chuyên biệt cho môn học
@router.post("/courses", response_model=SearchResponse)
async def search_courses(request: CourseSearchRequest):
    try:
        embedder = get_embedder()
        qdrant = get_qdrant_service()

        # Tạo Vector Embedding cho truy vấn và lọc riêng thực thể COURSE đang ACTIVE
        query_vector = embedder.embed_query(request.query)

        results = qdrant.search(
            query_vector=query_vector,
            entity_types=["COURSE"],
            campus_id=request.campus_id,
            major_id=request.major_id,
            status_filter=["ACTIVE"],
            limit=request.limit,
            score_threshold=request.score_threshold,
        )

        return SearchResponse(
            query=request.query,
            total=len(results),
            results=results,
        )
    except Exception as e:
        logger.error("Error in search_courses: %s", e)
        raise HTTPException(status_code=500, detail=str(e))


# Endpoint quản trị kích hoạt backfill dữ liệu ban đầu vào Qdrant chạy nền (tận dụng model đã nạp sẵn)
@router.post("/admin/backfill")
async def trigger_backfill(background_tasks: BackgroundTasks):
    from app.scripts.backfill import run_backfill
    background_tasks.add_task(run_backfill)
    return {
        "status": "started",
        "message": "Initial backfill started in background. Check pod logs for progress."
    }
