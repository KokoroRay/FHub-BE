import logging
from typing import Iterable, List
import numpy as np

logger = logging.getLogger("ai_service.embedder")

_embedder_instance = None


class FastEmbedder:
    def __init__(self, model_name: str = "intfloat/multilingual-e5-large"):
        self.model_name = model_name
        self._model = None

    def _get_model(self):
        if self._model is None:
            logger.info("Initializing embedding model: %s (Self-hosted ONNX Runtime)...", self.model_name)
            try:
                from fastembed import TextEmbedding
                self._model = TextEmbedding(model_name=self.model_name)
                logger.info("Embedding model %s loaded successfully.", self.model_name)
            except Exception as e:
                logger.error("Failed to load fastembed model %s: %s", self.model_name, e)
                raise
        return self._model

    def embed_query(self, query: str) -> List[float]:
        """Embed a single search query (prefixed with query: for E5 models if needed)."""
        cleaned = (query or "").strip()
        if not cleaned:
            return [0.0] * 1024
        # E5 model convention recommends query prefix for asymmetric search
        formatted_query = f"query: {cleaned}"
        model = self._get_model()
        vectors = list(model.embed([formatted_query]))
        return vectors[0].tolist()

    def embed_documents(self, documents: List[str], batch_size: int = 32) -> List[List[float]]:
        """Embed a list of documents in batches (prefixed with passage: for E5 models)."""
        if not documents:
            return []
        formatted_docs = [f"passage: {(doc or '').strip() or ' '}" for doc in documents]
        model = self._get_model()
        results: List[List[float]] = []
        for vec in model.embed(formatted_docs, batch_size=batch_size):
            results.append(vec.tolist())
        return results


def get_embedder() -> FastEmbedder:
    global _embedder_instance
    if _embedder_instance is None:
        from app.core.config import settings
        _embedder_instance = FastEmbedder(model_name=settings.EMBEDDING_MODEL_NAME)
    return _embedder_instance
