# FHub AI Semantic Search Service

Service AI phục vụ tìm kiếm ngữ nghĩa (Semantic Search) & tìm kiếm đa thực thể (Global Search: Courses, Users, Articles, Questions, Study Materials) cho hệ thống **FHub**.

## Kiến trúc & Công nghệ
- **Ngôn ngữ & Framework:** Python 3.11, FastAPI, Uvicorn, AIOKafka.
- **Vector Database:** Qdrant Cloud (`fhub_knowledge_base`).
- **Embedding Model (Self-hosted):** `intfloat/multilingual-e5-large` qua **`fastembed`** (ONNX Runtime trực tiếp trên CPU, kích thước vector 1024 chiều, tối ưu hóa đa ngôn ngữ Việt - Anh).
- **Event-Driven Sync:** Apache Kafka (`kafka.backend.svc.cluster.local:9092`), lắng nghe:
  - `fhub.content-service.events.v2`
  - `fhub.taxonomy-service.events.v2`
  - `fhub.profile-service.events.v2`
  - `fhub.identity-service.events.v2`

---

## Cấu trúc thư mục
```
ai-service/
├── app/
│   ├── api/
│   │   ├── routes/
│   │   │   ├── health.py        # /health, /api/ai/health
│   │   │   └── search.py        # /api/ai/search, /api/ai/search/users, /api/ai/search/courses
│   │   └── main.py              # FastAPI application entrypoint
│   ├── core/
│   │   └── config.py            # Quản lý env & cấu hình
│   ├── engine/
│   │   └── embedder.py          # Wrapper FastEmbed BAAI/bge-m3 (Self-hosted)
│   ├── vector_db/
│   │   └── qdrant_client.py     # Qdrant client, init collections, payload index, upsert/delete/search
│   ├── worker/
│   │   └── kafka_consumer.py    # Kafka consumer worker tự động index nội dung mới
│   └── scripts/
│       └── backfill.py          # Script nạp dữ liệu lịch sử từ LXC 101 & 103 lên Qdrant
├── Dockerfile                   # Dockerfile tối ưu, pre-cache model weights
├── requirements.txt
└── README.md
```

---

## Endpoints

### 1. Healthcheck
- `GET /api/ai/health`
  - Kiểm tra trạng thái service và kết nối tới Qdrant cluster.

### 2. Tìm kiếm ngữ nghĩa tổng hợp (Global Search)
- `POST /api/ai/search`
  ```json
  {
    "query": "cách lập trình bất đồng bộ trong C#",
    "entity_types": ["COURSE", "ARTICLE", "QUESTION", "USER"],
    "campus_id": 1,
    "limit": 10
  }
  ```

### 3. Tìm kiếm sinh viên / người dùng (User Search)
- `POST /api/ai/search/users`
  ```json
  {
    "query": "sinh viên ngành phần mềm đam mê backend AI",
    "campus_id": 1,
    "limit": 10
  }
  ```

### 4. Tìm kiếm môn học (Course Search)
- `POST /api/ai/search/courses`
  ```json
  {
    "query": "lập trình web react nodejs",
    "limit": 10
  }
  ```

### 5. Phát hiện Backlink độc hại (PhoBERT Base v9 + VnCoreNLP)
- `GET /api/ai/backlinks/status`
  - Kiểm tra trạng thái nạp trọng số `phobert_base_v9` (15 nhãn chi tiết $\rightarrow$ ánh xạ ra 4 nhóm: `An toàn`, `Cờ bạc`, `Phim lậu`, `Bán hàng`).
- `POST /api/ai/backlinks/predict`
  - Phân loại 1 đường link (tự động cào `<title>` và `<meta name="description">`) hoặc phân loại trực tiếp đoạn văn bản:
  ```json
  {
    "url": "https://example.com",
    "fetch_metadata": true
  }
  ```
- `POST /api/ai/backlinks/predict-batch`
  - Phân loại hàng loạt backlink (tương thích định dạng JSON trong Notebook huấn luyện).
- `POST /api/ai/backlinks/scan-content`
  - Tự động trích xuất toàn bộ URL từ tiêu đề và nội dung bài viết (`Article`, `Question`, `StudyMaterial`), cào metadata và phân loại bằng PhoBERT để trả về quyết định kiểm duyệt (`APPROVE` hoặc `AUTO_REJECT`).

---

## Chạy script nạp dữ liệu ban đầu (Backfill)
Từ thư mục `ai-service`:
```bash
python -m app.scripts.backfill
```
