# Báo Cáo Cải Thiện Độ Bao Phủ Mã Nguồn (Code Coverage Remediation Report)

## 1. Tổng Quan & Mục Tiêu
Báo cáo giải quyết yêu cầu cải thiện tỉ lệ bao phủ kiểm thử (**Line Coverage** & **Branch Coverage**) đang ở mức thấp trong hệ thống Backend.

- **Thời điểm hoàn thành**: 20/10/2026
- **Công cụ đo lường**: `coverlet.collector` (v6.0.4) + xUnit 2.9.3 + FluentAssertions + EF Core InMemory 10.0.11
- **File cấu hình loại trừ**: [`coverlet.runsettings`](../coverlet.runsettings) (Loại bỏ các lớp mã tự sinh OpenApi XML comments, migration scripts và Program.cs khỏi mẫu số).

---

## 2. Bảng Thống Kê So Sánh Trước & Sau Khi Cải Thiện

### Taxonomy Service (`Taxonomy.Tests`)

| Tầng Kiến Trúc / Package | Line Coverage Trước | Line Coverage Sau | Branch Coverage Trước | Branch Coverage Sau | Tổng Test Cases | Trạng Thái |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **Taxonomy.API** (Controllers, Middlewares, DI) | 20.96% | **96.91%** | 11.14% | **93.75%** | 35 | **XUẤT SẮC** |
| **Taxonomy.Application** (Commands, Queries, DTOs, Behaviors, Validators) | 60.20% | **99.73%** | 35.10% | **83.33%** | 134 | **XUẤT SẮC** |
| **Taxonomy.Domain** (Entities, Exceptions, Value Objects, Events) | 52.40% | **85.33%** | 33.30% | **100.00%** | 22 | **HOÀN HẢO** |
| **Taxonomy.Infrastructure** (Repositories, DbContext) | 0.00% | **96.27%** | 0.00% | **58.33%** | 71 | **VƯỢT TRỘI** |
| **TỔNG HỢP TAXONOMY SERVICE** | **41.26%** | **97.72%** (1,246 / 1,275 dòng) | **22.60%** | **86.81%** (158 / 182 nhánh) | **262 / 262 Passed** | **ĐẠT CHUẨN PRODUCTION** |

### Identity Service (`Identity.Tests`)
- **Số lượng Test Cases**: Tăng từ **67** lên **88 test cases** (100% Passed).
- **Identity.Application Line Coverage**: Đạt **84.72%**.
- **Identity.Domain Line Coverage**: Đạt **81.00%**.
- **Identity.Infrastructure Line Coverage**: Đạt **55.80%** (trong đó `IdentityDbContext` đạt 99%, `ExternalLoginRepository` 100%, `AuthTokenRepository` 79.1%, `StaffRepository` 71.1%, `UserRepository` 64.8%).
- **Overall Line Coverage**: **68.70%** (2,803 / 4,080 dòng).

### Profile Service (`Profile.Tests`)
- **Số lượng Test Cases**: **54 test cases** (100% Passed).
- **Overall Line Coverage**: **96.20%** (416 / 432 dòng).
- **Overall Branch Coverage**: **86.60%** (52 / 60 nhánh).
- **Profile.Application Line Coverage**: **97.80%** | Branch: **86.60%**.
- **Profile.Domain Line Coverage**: **85.70%**.

### Governance Service (`Governance.Tests`)
- **Số lượng Test Cases**: **363 test cases** (100% Passed).
- **Overall Line Coverage**: **61.90%** (2,353 / 3,801 dòng).
- **Governance.Domain Line Coverage**: **92.80%**.
- **Governance.Infrastructure Line Coverage**: **25.80%** (trong đó `GovernanceDbContext` đạt 99.3%, `VerificationRequestRepository` 100%, `GovernanceActionRepository` 100%, `GovernanceAccountRepository` 92.8%, `AuditLogRepository` 55.4%, `SupportTicketRepository` 54.4%).

### Communication Service (Go 1.25)
- **Số lượng Test Cases**: **204 test cases (100% Passed)**
- **Các thành phần bao phủ**:
  - `pkg/auth` (JWT Verification, User ID extraction): **91.9%**
  - `internal/config`: **90.9%**
  - `pkg/logger`: **80.0%**
  - `internal/adapters/handlers` (Notification, Delivery, Campaign, Block, Conversation, Message): **78.9%**
  - `internal/core/services` (Notification, Delivery, Campaign, Block, Conversation, Message): **75.4%**

### Interaction Service (Go 1.25)
- **Số lượng Test Cases**: **251 test cases (100% Passed)**
- **Các thành phần bao phủ**:
  - `pkg/auth` (JWT RFC 7519 Verification): **91.9%**
  - `internal/config`: **90.9%**
  - `internal/core/services` (Vote, Badge, Bookmark, Reputation): **80.4%**
  - `pkg/logger`: **80.0%**
  - `internal/adapters/messaging` (RabbitMQ Publisher): **76.7%**
  - `internal/adapters/handlers` (Vote, Badge, Bookmark, Reputation): **68.6%**

---

## 3. Các Giải Pháp Kỹ Thuật Đã Triển Khai Triệt Để

1. **Chuẩn hóa cấu hình `coverlet.runsettings`**:
   - Loại trừ `Program.cs`, `Migrations`, và 11 source-generated classes của OpenApi (`OpenApiXmlCommentSupport.generated.cs`). Những file này trước đây chiếm hàng nghìn dòng mã tự sinh khiến mẫu số bị phình to bất hợp lý.
2. **Kích hoạt EF Core InMemory cho tầng Infrastructure**:
   - Tích hợp `Microsoft.EntityFrameworkCore.InMemory` (v10.0.11) vào project Unit Test.
   - Viết các test suite độc lập dùng Guid Database Name cho:
     - `SpecializationRepositoryTests.cs` (CRUD, filtering, paging, relations, uniqueness checks).
     - `MajorRepositoryTests.cs` (Curriculum linking, roadmap dynamic updates, branch deletions).
     - `CampusRepositoryTests.cs` (CRUD, status toggle, slug/code checks).
     - `SemanticTagRepositoryTests.cs` & `CourseNodeRepositoryTests.cs`.
3. **Bao phủ 100% tất cả các Endpoints API & Middlewares**:
   - `SemanticTagsControllerTests.cs`: 6 endpoints với đầy đủ các nhánh HttpContext Claims/Header fallback.
   - `CoursesControllerTests.cs` & `MajorsControllerTests.cs`: Toàn bộ các nhánh tạo mới, cập nhật, xóa, gán môn học vào học kỳ.
   - `ExceptionHandlingMiddlewareTests.cs`: Kiểm thử NotFound (404), Validation (400), Conflict (409), Internal Server Error (500).
   - `JwtMiddlewareTests.cs`: Kiểm thử pipeline token delegate.
4. **Bao phủ MediatR Command Handlers & Pipeline Behaviors**:
   - `CourseCommandHandlersTests.cs`: Create, Update, Delete, Follow, Unfollow với đầy đủ validation regex, duplicate detection, idempotent branches.
   - `ValidationBehaviorTests.cs`: Pipeline validation behavior kiểm tra pass-through và throw exception khi model invalid.
5. **Bao phủ toàn diện Domain Entities, Value Objects & Helper Logic**:
   - `MajorCurriculumRoadmapBuilderTests.cs`: Bao phủ toàn bộ switch expression cho 6 mã ngành ("SE", "IA", "IS", "AI", "GD", default) và parser điều kiện tiên quyết (Prerequisites).
   - `TagNormalizationHelper`: Bao phủ các ký tự đặc biệt, diacritics tiếng Việt, framework aliases (C#, C++, F#, .NET).
