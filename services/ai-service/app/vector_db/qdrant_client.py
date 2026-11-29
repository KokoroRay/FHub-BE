import logging
import uuid
from typing import Any, Dict, List, Optional
from qdrant_client import QdrantClient
from qdrant_client.http import models
from app.core.config import settings

logger = logging.getLogger("ai_service.qdrant")

# Namespace UUID cố định của FHub để sinh point ID tất định (deterministic)
NAMESPACE_FHUB = uuid.UUID("a7e8b8c2-3e4b-4b19-94b2-c0e668a9b740")


# Sinh UUIDv5 tất định từ loại thực thể và ID để tránh trùng lặp ID giữa các bảng
def generate_point_id(entity_type: str, entity_id: Any) -> str:
    unique_key = f"{str(entity_type).upper()}:{str(entity_id)}"
    return str(uuid.uuid5(NAMESPACE_FHUB, unique_key))


# Dịch vụ quản lý kết nối, lập chỉ mục và tìm kiếm Vector trên Qdrant
class QdrantService:
    # Khởi tạo QdrantClient từ thông số URL, API Key và timeout trong cấu hình
    def __init__(self):
        self.client = QdrantClient(
            url=settings.QDRANT_URL,
            api_key=settings.QDRANT_API_KEY,
            timeout=settings.QDRANT_TIMEOUT,
        )
        self.collection_name = settings.QDRANT_COLLECTION

    # Đảm bảo collection tồn tại; nếu chưa có thì tạo mới kèm cấu hình Vector và Payload index
    def ensure_collection(self):
        try:
            # Bước 1: Lấy danh sách các collection hiện có trên Qdrant
            collections_res = self.client.get_collections()
            existing_names = [col.name for col in collections_res.collections]
            if self.collection_name not in existing_names:
                logger.info("Collection '%s' does not exist. Creating...", self.collection_name)
                # Bước 2: Tạo collection với độ đo Cosine và ngưỡng lập chỉ mục HNSW
                self.client.create_collection(
                    collection_name=self.collection_name,
                    vectors_config=models.VectorParams(
                        size=settings.EMBEDDING_DIMENSION,
                        distance=models.Distance.COSINE,
                    ),
                    optimizers_config=models.OptimizersConfigDiff(
                        indexing_threshold=10000,
                    ),
                )
                logger.info("Collection '%s' created.", self.collection_name)

                # Bước 3: Tạo Payload index cho các trường lọc phổ biến để tăng tốc truy vấn
                index_fields = [
                    ("entity_type", models.PayloadSchemaType.KEYWORD),
                    ("entity_id", models.PayloadSchemaType.INTEGER),
                    ("status", models.PayloadSchemaType.KEYWORD),
                    ("course_id", models.PayloadSchemaType.INTEGER),
                    ("campus_id", models.PayloadSchemaType.INTEGER),
                    ("major_id", models.PayloadSchemaType.INTEGER),
                    ("student_code", models.PayloadSchemaType.KEYWORD),
                    ("created_at", models.PayloadSchemaType.INTEGER),
                ]
                for field_name, schema_type in index_fields:
                    try:
                        self.client.create_payload_index(
                            collection_name=self.collection_name,
                            field_name=field_name,
                            field_schema=schema_type,
                        )
                        logger.info("Payload index created for '%s'.", field_name)
                    except Exception as ie:
                        logger.warning("Failed or index already exists for '%s': %s", field_name, ie)
            else:
                logger.info("Qdrant collection '%s' is ready.", self.collection_name)
        except Exception as e:
            logger.error("Error during Qdrant collection check: %s", e)
            raise

    # Thêm mới hoặc cập nhật (upsert) một điểm Vector đơn lẻ kèm Payload chuẩn hóa
    def upsert_entity(
        self,
        entity_type: str,
        entity_id: Any,
        vector: List[float],
        payload: Dict[str, Any],
    ):
        point_id = generate_point_id(entity_type, entity_id)
        point = models.PointStruct(
            id=point_id,
            vector=vector,
            payload={
                **payload,
                "entity_type": entity_type.upper(),
                "entity_id": int(entity_id),
            },
        )
        # Ghi bất đồng bộ (wait=False) để tối ưu thông lượng đồng bộ dữ liệu
        self.client.upsert(
            collection_name=self.collection_name,
            points=[point],
            wait=False,
        )

    # Thêm mới hoặc cập nhật (upsert) hàng loạt điểm Vector vào Qdrant
    def upsert_batch(self, points: List[models.PointStruct], wait: bool = False):
        if not points:
            return
        self.client.upsert(
            collection_name=self.collection_name,
            points=points,
            wait=wait,
        )

    # Xóa một thực thể khỏi Qdrant theo loại thực thể và ID
    def delete_entity(self, entity_type: str, entity_id: Any):
        point_id = generate_point_id(entity_type, entity_id)
        self.client.delete(
            collection_name=self.collection_name,
            points_selector=models.PointIdsList(points=[point_id]),
            wait=False,
        )

    # Tìm kiếm ngữ nghĩa theo Vector truy vấn kết hợp bộ lọc Payload và ngưỡng điểm Cosine
    def search(
        self,
        query_vector: List[float],
        entity_types: Optional[List[str]] = None,
        campus_id: Optional[int] = None,
        major_id: Optional[int] = None,
        course_id: Optional[int] = None,
        status_filter: Optional[List[str]] = None,
        limit: int = 10,
        score_threshold: float = 0.25,
    ) -> List[Dict[str, Any]]:
        # Bước 1: Xây dựng danh sách điều kiện lọc bắt buộc (must) trên Payload
        must_conditions = []

        if entity_types:
            upper_types = [t.upper() for t in entity_types]
            must_conditions.append(
                models.FieldCondition(
                    key="entity_type",
                    match=models.MatchAny(any=upper_types),
                )
            )

        if status_filter:
            must_conditions.append(
                models.FieldCondition(
                    key="status",
                    match=models.MatchAny(any=status_filter),
                )
            )

        if campus_id is not None:
            must_conditions.append(
                models.FieldCondition(
                    key="campus_id",
                    match=models.MatchValue(value=campus_id),
                )
            )

        if major_id is not None:
            must_conditions.append(
                models.FieldCondition(
                    key="major_id",
                    match=models.MatchValue(value=major_id),
                )
            )

        if course_id is not None:
            must_conditions.append(
                models.FieldCondition(
                    key="course_id",
                    match=models.MatchValue(value=course_id),
                )
            )

        query_filter = models.Filter(must=must_conditions) if must_conditions else None

        # Bước 2: Gọi API query_points (qdrant-client >= 1.10) hoặc fallback sang search ở bản cũ
        if hasattr(self.client, "query_points"):
            response = self.client.query_points(
                collection_name=self.collection_name,
                query=query_vector,
                query_filter=query_filter,
                limit=limit,
                score_threshold=score_threshold,
                with_payload=True,
            )
            search_results = response.points
        else:
            search_results = self.client.search(
                collection_name=self.collection_name,
                query_vector=query_vector,
                query_filter=query_filter,
                limit=limit,
                score_threshold=score_threshold,
                with_payload=True,
            )

        # Bước 3: Trích xuất Payload, làm tròn điểm tương đồng (score) và gắn point_id
        output = []
        for res in search_results:
            item = dict(res.payload or {})
            item["score"] = round(float(res.score), 4)
            item["point_id"] = str(res.id)
            output.append(item)
        return output


# Biến singleton lưu giữ instance QdrantService dùng chung
_qdrant_instance = None


# Lấy singleton QdrantService để tái sử dụng kết nối Qdrant
def get_qdrant_service() -> QdrantService:
    global _qdrant_instance
    if _qdrant_instance is None:
        _qdrant_instance = QdrantService()
    return _qdrant_instance
