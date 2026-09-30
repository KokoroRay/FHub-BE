# Article Management — Student, Content service

## Phạm vi

Chỉ triển khai 5 chức năng: Create Article (rich-text), Update Article, Delete Article, View Article Detail và View Articles List. Kèm unit test, kiểm thử API/PostgreSQL và collection Postman. Không triển khai chức năng Taxonomy, Topic, đăng nhập/phát token hay thay đổi Docker, Kubernetes, CI.

Giữ cấu trúc .NET 10 hiện tại: API gọi MediatR; Application chứa command/query, handler, validator và interface; Infrastructure triển khai repository EF Core và sanitizer; Domain giữ entity Article/ContentTag. Không có frontend. Nội dung rich-text là chuỗi HTML nằm trong JSON, lưu tại Articles.Content.

Giữ nguyên DB_V3 và deploy/init-db.sql. Content dùng database đã được tạo từ script DB-first, không tự tạo bảng/migration khi khởi động. Không thêm bảng/cột nghiệp vụ. PostgreSQL xmin được dùng để kiểm tra cập nhật đồng thời; các timestamp không có timezone được xử lý theo UTC.

## SemanticTags

Article nhận danh sách SemanticTagIds và lưu quan hệ vào Content.ContentTags. Kiểm tra tối đa 10 ID, ID dương, không trùng; danh sách rỗng được chấp nhận. PUT thay thế toàn bộ danh sách, null/không truyền nghĩa là bỏ phân loại hiện tại.

Các ID là tham chiếu logic đúng theo DB_V3. **Không kiểm tra sự tồn tại hoặc trạng thái ACTIVE của tag**, không gọi Taxonomy API và không đọc trực tiếp schema của service khác. Nguồn cung cấp danh sách tag và quản lý tag nằm ngoài phạm vi Article. Người gọi cần cung cấp ID tag phù hợp.

## Cấu hình chạy Content

Cấu hình riêng cho Content service bằng biến môi trường hoặc cấu hình local:

```text
Jwt__Key=<secret tối thiểu 32 UTF-8 bytes>
Jwt__Issuer=<issuer của token>
Jwt__Audience=<audience của token>
ConnectionStrings__DefaultConnection=<connection string tới DB đã có schema Content>
```

```powershell
# Chạy từ thư mục gốc repository, sau khi đặt cấu hình trên:
dotnet run --project services/content-service/Content.API
```

API local mặc định http://localhost:5121. JWT dùng HS256, claim sub là ID người dùng dương và role là Student. Kiểm tra chữ ký, issuer, audience và thời hạn. Tác giả lấy từ JWT, không nhận từ body. API đăng nhập/phát token không thuộc thay đổi này; khi dùng Postman cần tự cung cấp token hợp lệ theo cấu hình. Không có endpoint hay script bỏ qua xác thực.

## API

| Method | Endpoint | Kết quả thành công |
|---|---|---|
| POST | /api/content/articles | 201, Location, ETag |
| PUT | /api/content/articles/{id} | 200, ETag |
| DELETE | /api/content/articles/{id} | 200 |
| GET | /api/content/articles/{id} | 200, ETag |
| GET | /api/content/articles | 200, danh sách phân trang |

Ví dụ body tạo/sửa:

```json
{
  "title": "Học LINQ",
  "summary": "Ví dụ thực hành",
  "content": "<h2>Lọc dữ liệu</h2><p>Sử dụng <strong>Where</strong>.</p>",
  "coverImageUrl": "https://example.org/cover.png",
  "status": "DRAFT",
  "semanticTagIds": [1, 2]
}
```

- Title bắt buộc, tối đa 300 ký tự; Summary và CoverImageUrl tùy chọn, tối đa 1000 ký tự.
- Content bắt buộc, tối đa 256000 UTF-8 bytes. Loại bỏ script, event handler, iframe, SVG, style và URL nguy hiểm; nội dung sau làm sạch phải còn chữ hoặc ảnh hợp lệ. Không upload hay tải ảnh về server. Giới hạn request 1 MiB.
- Hỗ trợ DRAFT và PUBLISHED. Có thể tạo nháp hoặc xuất bản ngay; nháp được chuyển sang xuất bản. Sửa bài đã xuất bản giữ PublishedAt ban đầu; không chuyển ngược thành nháp. Không sửa bài đang ở trạng thái kiểm duyệt khác.
- Chỉ tác giả được sửa/xóa. Xóa mềm bằng DeletedAt, giữ quan hệ tag/comment/series. Bài đã xóa không còn xuất hiện trong đọc chi tiết/danh sách; xóa lại trả 404.
- Student đọc bài PUBLISHED; nháp chỉ tác giả được xem. Bài ẩn không được trả về.

Danh sách nhận search (tìm tiêu đề, tối đa 200 ký tự), authorUserId, semanticTagId, mine, status, pageNumber (1–100000), pageSize (1–100, mặc định 20). Mặc định chỉ trả PUBLISHED. mine=true lấy nháp/bài đã xuất bản của người gọi; lọc DRAFT phải dùng mine=true. Sắp xếp CreatedAt giảm dần, rồi ArticleId giảm dần. Danh sách không trả toàn bộ nội dung rich-text. TotalCount và items được đọc bằng hai truy vấn nên có thể chênh lệch khi có thay đổi đồng thời.

Response có success, message, data, errors, code, traceId. Lỗi hệ thống không trả thông tin DB/stack trace. ID dùng PostgreSQL BIGINT/C# long.

### Sửa/xóa đồng thời

GET/POST/PUT trả ETag, ví dụ `"12345"`. Gửi đúng giá trị này qua header If-Match khi PUT/DELETE. Thiếu header trả 428; sai định dạng trả 400; phiên bản cũ trả 412 và cần tải lại bài. Không nhận wildcard, weak ETag hoặc nhiều ETag. Cập nhật Article và ContentTags chung transaction; xung đột rollback toàn bộ. UpdatedAt được đọc lại từ trigger DB.

Các lỗi khác: 400 đầu vào sai, 401 token thiếu/không hợp lệ, 403 sai role/chủ bài, 404 không có bài khả dụng, 409 chuyển trạng thái không hợp lệ, 413 request quá lớn, 503 DB tạm thời không khả dụng, 500 lỗi bất ngờ kèm traceId.

## Kiểm thử

```powershell
dotnet test services/content-service/content-service.slnx
```

Các test API dùng pipeline ASP.NET và JWT thật được tạo bên trong test. Test PostgreSQL được bỏ qua rõ ràng nếu thiếu TEST_POSTGRES_ADMIN. Để chạy, đặt connection string tới PostgreSQL test với quyền CREATE DATABASE:

```powershell
$env:TEST_POSTGRES_ADMIN = '<PostgreSQL test admin connection string>'
dotnet test services/content-service/content-service.slnx --configuration Release
```

Fixture tạo database ngẫu nhiên fhub_article_test_*, áp dụng script gốc, kiểm tra lưu bài/tag, trigger, xmin, rollback, danh sách và xóa mềm; sau đó chỉ xóa database test do chính fixture tạo. Không thay đổi database ứng dụng. Không sửa workflow CI.

## Postman

Import `docs/postman/ArticleManagement.postman_collection.json`. Collection có 29 request, tất cả thuộc 5 API Article. Đặt biến:

- baseUrl: http://localhost:5121
- studentToken: token Student A
- otherStudentToken: token Student B khác A
- nonStudentToken: token hợp lệ nhưng role không phải Student
- semanticTagId: ID tag để phân loại bài test

Chạy theo thứ tự trong môi trường test. Collection tự lưu articleId, ETag và phiên bản cũ; kiểm tra CRUD, phân loại, quyền sở hữu, nháp/xuất bản, XSS, validation, token, cập nhật đồng thời và xóa mềm. Collection tạo rồi xóa mềm bài của chính nó. Không có request ngoài Article hay yêu cầu chạy Taxonomy service.
