import logging
from typing import Any, Dict, List, Optional
from fastapi import APIRouter, HTTPException, Query, BackgroundTasks
from pydantic import BaseModel, Field
from app.engine.embedder import get_embedder
from app.vector_db.qdrant_client import get_qdrant_service

# Logger và router cho nhóm API tìm kiếm ngữ nghĩa
logger = logging.getLogger("ai_service.api.search")
router = APIRouter(prefix="/api/ai/search", tags=["Semantic Search"])
recommendations_router = APIRouter(prefix="/api/ai/recommendations", tags=["Personalized Recommendations"])


# Schema request cho tìm kiếm ngữ nghĩa tổng hợp trên nhiều loại thực thể
class GlobalSearchRequest(BaseModel):
    query: str = Field(..., min_length=1, description="Natural language search query")
    entity_types: Optional[List[str]] = Field(
        default=None,
        description="Filter by types: ['COURSE', 'USER', 'ARTICLE', 'QUESTION', 'STUDY_MATERIAL', 'WORKFLOW']"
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


# Schema request cho đề xuất nội dung cá nhân hóa (UC20.2 - View Personalized Recommendations)
class RecommendationRequest(BaseModel):
    user_id: Optional[int] = Field(default=None, description="Optional authenticated User ID")
    campus_id: Optional[int] = Field(default=None, description="User Campus ID for Glocal filtering")
    major_id: Optional[int] = Field(default=None, description="User Major ID")
    major_name: Optional[str] = Field(default=None, description="Major name for semantic context")
    course_codes: Optional[List[str]] = Field(default=None, description="Followed or enrolled course codes")
    interest_keywords: Optional[List[str]] = Field(default=None, description="Academic interest keywords or tags")
    entity_types: Optional[List[str]] = Field(
        default=None,
        description="Content types to recommend: ['ARTICLE', 'QUESTION', 'STUDY_MATERIAL', 'WORKFLOW']"
    )
    limit: int = Field(default=10, ge=1, le=50)
    score_threshold: float = Field(default=0.15, ge=0.0, le=1.0)


@recommendations_router.post("", response_model=SearchResponse)
async def get_personalized_recommendations(request: RecommendationRequest):
    try:
        embedder = get_embedder()
        qdrant = get_qdrant_service()

        context_parts: List[str] = []
        if request.major_name:
            context_parts.append(f"Chuyên ngành {request.major_name}")
        if request.course_codes:
            context_parts.append("Môn học " + ", ".join(request.course_codes[:10]))
        if request.interest_keywords:
            context_parts.append("Chủ đề quan tâm " + ", ".join(request.interest_keywords[:10]))

        semantic_profile = ". ".join(context_parts) if context_parts else "Tài liệu học tập, bài viết kiến thức và hỏi đáp FPT University"
        query_vector = embedder.embed_query(semantic_profile)

        target_types = request.entity_types or ["ARTICLE", "QUESTION", "STUDY_MATERIAL", "WORKFLOW"]
        valid_statuses = ["ACTIVE", "PUBLISHED", "OPEN"]

        results = qdrant.search(
            query_vector=query_vector,
            entity_types=target_types,
            campus_id=request.campus_id,
            major_id=request.major_id,
            status_filter=valid_statuses,
            limit=request.limit,
            score_threshold=request.score_threshold,
        )

        # Fallback toàn hệ thống nếu bộ lọc campus/major trả về ít kết quả
        if len(results) < request.limit and (request.campus_id is not None or request.major_id is not None):
            broad_results = qdrant.search(
                query_vector=query_vector,
                entity_types=target_types,
                status_filter=valid_statuses,
                limit=request.limit,
                score_threshold=request.score_threshold,
            )
            seen = {(r.get("entity_type"), r.get("entity_id")) for r in results}
            for item in broad_results:
                key = (item.get("entity_type"), item.get("entity_id"))
                if key not in seen:
                    results.append(item)
                    seen.add(key)
                if len(results) >= request.limit:
                    break

        return SearchResponse(
            query=semantic_profile,
            total=len(results),
            results=results,
        )
    except Exception as e:
        logger.error("Error in get_personalized_recommendations: %s", e)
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
