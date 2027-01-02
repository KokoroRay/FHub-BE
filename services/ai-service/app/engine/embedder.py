import ctypes
import gc
import logging
import threading
import time
from typing import Iterable, List
import numpy as np

logger = logging.getLogger("ai_service.embedder")

# Biến singleton lưu giữ instance FastEmbedder dùng chung
_embedder_instance = None


def _trim_glibc_memory() -> None:
    """Trả bộ nhớ heap đã giải phóng về lại hệ điều hành Linux (glibc malloc_trim)."""
    try:
        ctypes.CDLL("libc.so.6").malloc_trim(0)
    except Exception:
        pass


# Lớp bọc (wrapper) tạo Vector Embedding sử dụng FastEmbed (ONNX Runtime)
class FastEmbedder:
    # Khởi tạo cấu hình tên model; model chỉ được nạp khi gọi lần đầu (lazy load)
    def __init__(self, model_name: str = "intfloat/multilingual-e5-large"):
        self.model_name = model_name
        self._model = None
        self._lock = threading.Lock()
        self._last_used_at: float = 0.0

    @property
    def is_loaded(self) -> bool:
        return self._model is not None

    # Nạp model TextEmbedding theo cơ chế lazy-loading để tiết kiệm tài nguyên khởi động
    def _get_model(self):
        with self._lock:
            self._last_used_at = time.monotonic()
            if self._model is None:
                logger.info("Waking up embedding model: %s (Self-hosted ONNX Runtime)...", self.model_name)
                try:
                    # Import động fastembed và khởi tạo ONNX Runtime model
                    from fastembed import TextEmbedding
                    self._model = TextEmbedding(model_name=self.model_name)
                    logger.info("Embedding model %s loaded successfully.", self.model_name)
                except Exception as e:
                    logger.error("Failed to load fastembed model %s: %s", self.model_name, e)
                    raise
            return self._model

    # Tự động đưa model vào trạng thái ngủ (giải phóng RAM) nếu không có request sau idle_seconds
    def unload_if_idle(self, idle_seconds: float) -> bool:
        if idle_seconds <= 0 or self._model is None:
            return False
        with self._lock:
            if self._model is None:
                return False
            if (time.monotonic() - self._last_used_at) < idle_seconds:
                return False
            self._model = None
        gc.collect()
        _trim_glibc_memory()
        logger.info("Embedding model %s unloaded to sleep mode after %.0fs idle.", self.model_name, idle_seconds)
        return True

    # Tạo Vector Embedding cho một câu truy vấn tìm kiếm đơn lẻ
    def embed_query(self, query: str) -> List[float]:
        # Chuẩn hóa chuỗi đầu vào; trả về Vector 0 (1024 chiều) nếu truy vấn rỗng
        cleaned = (query or "").strip()
        if not cleaned:
            return [0.0] * 1024
        # Thêm tiền tố 'query:' theo chuẩn model E5 cho tìm kiếm bất đối xứng
        formatted_query = f"query: {cleaned}"
        # Thực hiện inference và chuyển kết quả numpy array sang list Python
        model = self._get_model()
        vectors = list(model.embed([formatted_query]))
        return vectors[0].tolist()

    # Tạo Vector Embedding theo lô (batch) cho danh sách tài liệu
    def embed_documents(self, documents: List[str], batch_size: int = 32) -> List[List[float]]:
        if not documents:
            return []
        # Thêm tiền tố 'passage:' theo chuẩn model E5 và thay chuỗi rỗng bằng khoảng trắng
        formatted_docs = [f"passage: {(doc or '').strip() or ' '}" for doc in documents]
        # Chạy inference theo batch_size để tối ưu tốc độ và bộ nhớ
        model = self._get_model()
        results: List[List[float]] = []
        for vec in model.embed(formatted_docs, batch_size=batch_size):
            results.append(vec.tolist())
        return results


# Lấy singleton FastEmbedder theo tên model trong cấu hình
def get_embedder() -> FastEmbedder:
    global _embedder_instance
    if _embedder_instance is None:
        from app.core.config import settings
        _embedder_instance = FastEmbedder(model_name=settings.EMBEDDING_MODEL_NAME)
    return _embedder_instance
