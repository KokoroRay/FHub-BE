# FHub - Postman API Collections & Master Test Suite

Thư mục này chứa toàn bộ các file Postman Collections phục vụ cho việc kiểm thử tích hợp (Integration Tests) và End-to-End (E2E) của toàn bộ hệ thống microservices FHub.

---

## 🌟 1. Master Collection (File Tổng Hợp Toàn Bộ Dự Án)

- **File name**: [`FHub_Full_System_Master_Collection.postman_collection.json`](./FHub_Full_System_Master_Collection.postman_collection.json)
- **Tổng số Request**: **687 requests**
- **Tổng số Collection Variables**: **112 biến**
- **Phân loại**: Gồm **9 Module cấp 1** bao quát 100% chức năng:
  - **`00. Quick Start, Health Checks & Role Logins`**: Kiểm tra health check 7 services và 5 request Fast Login tự động lưu JWT token (`studentToken`, `adminToken`, `moderatorToken`, `schoolRepToken`, `alumniToken`).
  - **`01. Identity Service`**: Authentication, Google SSO, MFA / 2FA, Staff Account Management, Admin User Management.
  - **`02. Profile Service`**: Profile cá nhân & học tập, cài đặt riêng tư (Privacy), Feed Tuning, Muted Tags, Data Takeout (Export).
  - **`03. Taxonomy Service`**: Quản lý Campuses, Majors, Specializations, Semantic Tags, Course Nodes (Admin & Student).
  - **`04. Content Service`**: Q&A, Articles (ETag optimistic concurrency), Series, Study Materials (SSRF safety check), Course Evaluations, Verified Industry Knowledge (Alumni), Content Workflows, Tin tức (News).
  - **`05. Interaction Service`**: Vote Management (Upvote/Downvote), Bookmarks, Karma & Reputation tracking, Achievement Badges, Reputation & Badge Rules.
  - **`06. Governance Service`**: Community Content Moderation, Content Reports Queue & Processing, Tài khoản vi phạm & Phê duyệt xác minh thẻ sinh viên, Support Tickets (Staff & Student), System Audit Logs.
  - **`07. Communication Service`**: Direct Messages (1-on-1 Chat), Official Broadcasts (Admin & Student), In-App Notifications, Delivery Worker Queue.
  - **`08. Cross-Cutting & Admin Operations`**: Admin Dashboard Metrics, Major Matrix, Phân quyền Role & Tính năng cho Moderator/SchoolRep.

---

## 🚀 2. Hướng Dẫn Sử Dụng Trong Postman

1. Mở **Postman**, bấm nút **Import** (hoặc phím tắt `Ctrl + O`).
2. Chọn file [`FHub_Full_System_Master_Collection.postman_collection.json`](./FHub_Full_System_Master_Collection.postman_collection.json).
3. Postman sẽ import toàn bộ 687 requests có cấu trúc cây thư mục phân chia rõ ràng.
4. Mở folder **`00. Quick Start, Health Checks & Role Logins`**:
   - Chạy các request **Health Check** để xác nhận service đang chạy.
   - Chạy **Fast Login - Student** hoặc **Fast Login - Admin**: Test script sẽ tự động trích xuất JWT Token và lưu vào Collection Variables (`token`, `studentToken`, `adminToken`...).
5. Có thể chạy từng thư mục hoặc dùng tính năng **Run Collection** của Postman để kiểm thử tự động toàn bộ API.

---

## ⚙️ 3. Cấu Hình Cổng Dịch Vụ (Service Ports & Variables)

Trong Master Collection, các biến URL được cấu hình sẵn theo cổng của `docker-compose.yml`:

| Dịch vụ (Service) | Cổng Direct (Localhost) | Biến Collection Variable | Cổng qua API Gateway |
| :--- | :--- | :--- | :--- |
| **Identity Service** | `http://localhost:5111` | `{{identityUrl}}` | `{{baseUrl}}/api/auth` |
| **Profile Service** | `http://localhost:5267` | `{{profileUrl}}` | `{{baseUrl}}/api/profile` |
| **Taxonomy Service** | `http://localhost:5255` | `{{taxonomyUrl}}` | `{{baseUrl}}/api/taxonomy` |
| **Content Service** | `http://localhost:5121` | `{{contentUrl}}` | `{{baseUrl}}/api/content` |
| **Governance Service** | `http://localhost:5249` | `{{governanceUrl}}` | `{{baseUrl}}/api/governance` |
| **Interaction Service** | `http://localhost:8081` | `{{interactionUrl}}` | `{{baseUrl}}/api/interaction` |
| **Communication Service**| `http://localhost:8082` | `{{communicationUrl}}` | `{{baseUrl}}/api/communication` |
| **API Gateway / Fallback**| `http://localhost:5000` | `{{baseUrl}}` | `http://localhost:5000` |

> *Ghi chú:* Nếu bạn test qua API Gateway chạy ở cổng 5000, chỉ cần chỉnh sửa các biến `identityUrl`, `contentUrl`... thành `http://localhost:5000`.

---

## 📁 4. Danh Sách 40 Collections Thành Phần Riêng Lẻ

Nếu bạn muốn test độc lập từng service mà không cần import Master Collection:

### 4.1. Identity Service
- [`IdentityService.postman_collection.json`](./IdentityService.postman_collection.json)
- [`Staff_Account_Management.postman_collection.json`](./Staff_Account_Management.postman_collection.json)
- [`FHub_Admin_User_Management.postman_collection.json`](./FHub_Admin_User_Management.postman_collection.json)

### 4.2. Profile Service
- [`ProfileService.postman_collection.json`](./ProfileService.postman_collection.json)
- [`ProfileAndInteractionPostman.json`](./ProfileAndInteractionPostman.json)

### 4.3. Taxonomy Service
- [`Campus_Management.postman_collection.json`](./Campus_Management.postman_collection.json)
- [`Taxonomy_Major_Management.postman_collection.json`](./Taxonomy_Major_Management.postman_collection.json)
- [`Specialization_Management.postman_collection.json`](./Specialization_Management.postman_collection.json)
- [`SemanticTag_Management.postman_collection.json`](./SemanticTag_Management.postman_collection.json)
- [`CourseNodeManagement.postman_collection.json`](./CourseNodeManagement.postman_collection.json)
- [`Course_Node_Student_Management.postman_collection.json`](./Course_Node_Student_Management.postman_collection.json)
- [`FHub_Taxonomy_Course_Management.postman_collection.json`](./FHub_Taxonomy_Course_Management.postman_collection.json)

### 4.4. Content Service
- [`Question_Post_Management.postman_collection.json`](./Question_Post_Management.postman_collection.json)
- [`ArticleManagement.postman_collection.json`](./ArticleManagement.postman_collection.json)
- [`Series_Management.postman_collection.json`](./Series_Management.postman_collection.json)
- [`Study_Material_Management.postman_collection.json`](./Study_Material_Management.postman_collection.json)
- [`Course_Evaluation_Management.postman_collection.json`](./Course_Evaluation_Management.postman_collection.json)
- [`Verified_Industry_Knowledge.postman_collection.json`](./Verified_Industry_Knowledge.postman_collection.json)
- [`Workflow_Management.postman_collection.json`](./Workflow_Management.postman_collection.json)
- [`NewsManagement.postman_collection.json`](./NewsManagement.postman_collection.json)

### 4.5. Interaction Service
- [`Vote_Management.postman_collection.json`](./Vote_Management.postman_collection.json)
- [`Bookmark_Management.postman_collection.json`](./Bookmark_Management.postman_collection.json)
- [`InteractionService_Reputation.postman_collection.json`](./InteractionService_Reputation.postman_collection.json)
- [`InteractionService_BadgeManagement.postman_collection.json`](./InteractionService_BadgeManagement.postman_collection.json)
- [`InteractionService_ReputationRuleManagement.postman_collection.json`](./InteractionService_ReputationRuleManagement.postman_collection.json)
- [`UC09_ReputationRules_Student.postman_collection.json`](./UC09_ReputationRules_Student.postman_collection.json)

### 4.6. Governance Service
- [`Community_Content_Moderation.postman_collection.json`](./Community_Content_Moderation.postman_collection.json)
- [`GovernanceService_ContentReportManagement.postman_collection.json`](./GovernanceService_ContentReportManagement.postman_collection.json)
- [`Governance_ContentReports_And_Moderation.postman_collection.json`](./Governance_ContentReports_And_Moderation.postman_collection.json)
- [`GovernanceService_AccountVerification.postman_collection.json`](./GovernanceService_AccountVerification.postman_collection.json)
- [`Support_Ticket_Management.postman_collection.json`](./Support_Ticket_Management.postman_collection.json)
- [`Student_Support_Ticket_Management.postman_collection.json`](./Student_Support_Ticket_Management.postman_collection.json)
- [`GovernanceService_SystemLogManagement.postman_collection.json`](./GovernanceService_SystemLogManagement.postman_collection.json)

### 4.7. Communication Service
- [`Direct_Message_Management.postman_collection.json`](./Direct_Message_Management.postman_collection.json)
- [`Official_Broadcast_Management.postman_collection.json`](./Official_Broadcast_Management.postman_collection.json)
- [`Official_Broadcast_Student_Management.postman_collection.json`](./Official_Broadcast_Student_Management.postman_collection.json)
- [`FHub_Communication_Notification_Management.postman_collection.json`](./FHub_Communication_Notification_Management.postman_collection.json)
- [`DeliveryProcessing_Postman.json`](./DeliveryProcessing_Postman.json)

### 4.8. Cross-Cutting & Admin Features
- [`Admin_Dashboard_Major_User_Role.postman_collection.json`](./Admin_Dashboard_Major_User_Role.postman_collection.json)
- [`SchoolRep_Moderator_Features.postman_collection.json`](./SchoolRep_Moderator_Features.postman_collection.json)
