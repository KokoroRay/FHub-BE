import logging
from typing import Any, Dict, List, Optional
from fastapi import APIRouter, HTTPException, Query, BackgroundTasks
from pydantic import BaseModel, Field
from app.engine.embedder import get_embedder
from app.vector_db.qdrant_client import get_qdrant_service

logger = logging.getLogger("ai_service.api.search")
router = APIRouter(prefix="/api/ai/search", tags=["Semantic Search"])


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


class UserSearchRequest(BaseModel):
    query: str = Field(..., min_length=1, description="Search by name, student code, major or bio")
    campus_id: Optional[int] = None
    major_id: Optional[int] = None
    limit: int = Field(default=10, ge=1, le=50)
    score_threshold: float = Field(default=0.20, ge=0.0, le=1.0)


class CourseSearchRequest(BaseModel):
    query: str = Field(..., min_length=1, description="Search course by code, subject name or description")
    campus_id: Optional[int] = None
    major_id: Optional[int] = None
    limit: int = Field(default=10, ge=1, le=50)
    score_threshold: float = Field(default=0.20, ge=0.0, le=1.0)


class SearchResponse(BaseModel):
    query: str
    total: int
    results: List[Dict[str, Any]]


@router.post("", response_model=SearchResponse)
async def global_semantic_search(request: GlobalSearchRequest):
    """
    Unified Semantic Search across Courses, Users, Articles, Questions, and Study Materials.
    """
    try:
        embedder = get_embedder()
        qdrant = get_qdrant_service()

        query_vector = embedder.embed_query(request.query)

        # Allow valid active statuses
        valid_statuses = ["ACTIVE", "PUBLISHED", "OPEN"]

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


@router.post("/users", response_model=SearchResponse)
async def search_users(request: UserSearchRequest):
    """
    Specialized Semantic & Keyword Search for Users / Students.
    """
    try:
        embedder = get_embedder()
        qdrant = get_qdrant_service()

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


@router.post("/courses", response_model=SearchResponse)
async def search_courses(request: CourseSearchRequest):
    """
    Specialized Semantic Search for Courses.
    """
    try:
        embedder = get_embedder()
        qdrant = get_qdrant_service()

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


@router.post("/admin/backfill")
async def trigger_backfill(background_tasks: BackgroundTasks):
    """
    Trigger initial backfill of courses, questions, and users into Qdrant.
    Runs asynchronously in the background using the already-loaded model without extra RAM overhead.
    """
    from app.scripts.backfill import run_backfill
    background_tasks.add_task(run_backfill)
    return {
        "status": "started",
        "message": "Initial backfill started in background. Check pod logs for progress."
    }
