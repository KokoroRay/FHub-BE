import logging
from typing import Any, Dict, List, Optional
from fastapi import APIRouter, HTTPException
from pydantic import BaseModel, Field
from app.engine.backlink_detector import get_backlink_detector

logger = logging.getLogger("ai_service.api.backlink")
router = APIRouter(prefix="/api/ai/backlinks", tags=["Malicious Backlink Detection"])


class BacklinkItemInput(BaseModel):
    url: str = Field(..., min_length=1, description="Backlink URL to inspect")
    domain: Optional[str] = Field(default=None, description="Optional source/target domain")
    title: Optional[str] = Field(default=None, description="Optional pre-scraped page title")
    description: Optional[str] = Field(default=None, description="Optional pre-scraped meta description")


class PredictBacklinkRequest(BaseModel):
    url: Optional[str] = Field(default=None, description="Backlink URL to scrape and classify")
    text: Optional[str] = Field(default=None, description="Direct text (title + description) to classify without scraping")
    title: Optional[str] = Field(default=None, description="Page title")
    description: Optional[str] = Field(default=None, description="Page meta description")
    fetch_metadata: bool = Field(default=True, description="Automatically fetch title & description from URL if text is empty")


class BatchPredictBacklinkRequest(BaseModel):
    items: List[BacklinkItemInput] = Field(..., min_length=1, max_length=50)
    fetch_metadata: bool = Field(default=True, description="Automatically fetch metadata for items missing title/description")


class ScanContentBacklinksRequest(BaseModel):
    title: str = Field(default="", description="Post/Article/Question title")
    content: str = Field(default="", description="Post/Article/Question Markdown or HTML body")
    urls: Optional[List[str]] = Field(default=None, description="Optional explicit list of URLs to scan")
    fetch_metadata: bool = Field(default=True, description="Scrape target URLs for title and meta description")


@router.get("/status")
async def backlink_model_status():
    """Return status of the PhoBERT Malicious Backlink Detection model."""
    detector = get_backlink_detector()
    return detector.get_status()


@router.post("/predict")
async def predict_single_backlink(request: PredictBacklinkRequest):
    """
    Classify a single backlink URL or pre-extracted text into:
    - 'An toàn' (Safe)
    - 'Cờ bạc' (Gambling)
    - 'Phim lậu' (Pirated Movies)
    - 'Bán hàng' (Spam E-commerce / Sales)
    """
    if not request.url and not request.text and not request.title and not request.description:
        raise HTTPException(status_code=400, detail="Provide at least 'url' or 'text' (or 'title'/'description').")

    try:
        detector = get_backlink_detector()
        if request.text and not request.url:
            return detector.classify_text(text=request.text, url="")

        return await detector.analyze_backlink(
            url=request.url or "",
            title=request.title,
            description=request.description or request.text,
            fetch_if_missing=request.fetch_metadata,
        )
    except Exception as e:
        logger.error("Error in predict_single_backlink: %s", e)
        raise HTTPException(status_code=500, detail=str(e))


@router.post("/predict-batch")
async def predict_batch_backlinks(request: BatchPredictBacklinkRequest):
    """
    Batch classify multiple backlinks (compatible with the notebook JSON inference format).
    """
    try:
        detector = get_backlink_detector()
        results: List[Dict[str, Any]] = []
        for item in request.items:
            res = await detector.analyze_backlink(
                url=item.url,
                title=item.title,
                description=item.description,
                fetch_if_missing=request.fetch_metadata,
            )
            if item.domain and not res.get("domain"):
                res["domain"] = item.domain
            results.append(res)

        malicious_count = sum(1 for r in results if r["is_malicious"])
        return {
            "total": len(results),
            "malicious_count": malicious_count,
            "results": results,
        }
    except Exception as e:
        logger.error("Error in predict_batch_backlinks: %s", e)
        raise HTTPException(status_code=500, detail=str(e))


@router.post("/scan-content")
async def scan_content_for_malicious_backlinks(request: ScanContentBacklinksRequest):
    """
    Extract all URLs/backlinks from an article or question body, scrape their metadata,
    classify them with PhoBERT Base v9, and return a moderation decision for content-service.
    """
    try:
        detector = get_backlink_detector()
        return await detector.scan_content_backlinks(
            title=request.title,
            content=request.content,
            urls=request.urls,
            fetch_metadata=request.fetch_metadata,
        )
    except Exception as e:
        logger.error("Error in scan_content_for_malicious_backlinks: %s", e)
        raise HTTPException(status_code=500, detail=str(e))
