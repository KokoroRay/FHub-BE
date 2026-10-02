-- ============================================================================
-- FHub Seed Script for Real Database Data
-- Populates Taxonomy, Governance, and Interaction with real FPT academic entities
-- ============================================================================

-- 1. Taxonomy.Campuses
INSERT INTO "Taxonomy"."Campuses" ("CampusCode", "CampusName", "Address", "City", "Description", "IsActive", "CreatedAt", "UpdatedAt")
VALUES 
    ('HL', 'FPT University Hoa Lac', 'Khu Cong nghe cao Hoa Lac, Km 29 Dai lo Thang Long, Thach That', 'Ha Noi', 'Tru so chinh Dai hoc FPT Ha Noi', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('HCM', 'FPT University Ho Chi Minh', 'Lo E2a-7, Duong D1 Khu Cong nghe cao, Long Thanh My, Thu Duc', 'Ho Chi Minh', 'Phan hieu Dai hoc FPT TP. Ho Chi Minh', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('DN', 'FPT University Da Nang', 'Khu do thi cong nghe FPT Da Nang, Hoa Hai, Ngu Hanh Son', 'Da Nang', 'Phan hieu Dai hoc FPT Da Nang', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('CT', 'FPT University Can Tho', 'So 600 duong Nguyen Van Cu (noi dai), An Binh, Ninh Kieu', 'Can Tho', 'Phan hieu Dai hoc FPT Can Tho', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('QN', 'FPT University Quy Nhon', 'Khu do thi moi An Phu Thinh, Nhon Binh & Dong Da', 'Quy Nhon', 'Phan hieu Dai hoc FPT Quy Nhon - AI Center', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT DO NOTHING;

-- 2. Taxonomy.Majors
INSERT INTO "Taxonomy"."Majors" ("MajorCode", "MajorName", "Description", "IsActive", "CreatedAt", "UpdatedAt")
VALUES 
    ('SE', 'Ky thuat Phan mem (Software Engineering)', 'Dao tao ky su phan mem chuyen sau kien truc he thong va cong nghe hien dai', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('IA', 'An toan Thong tin (Information Assurance)', 'Bao ve he thong mang, an ninh mang va mat ma hoc', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('IS', 'He thong Thong tin (Information Systems)', 'Phan tich, thiet ke va trien khai he thong thong tin doanh nghiep', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('AI', 'Tri tue Nhan tao (Artificial Intelligence)', 'Chuyen sau ve Machine Learning, Deep Learning, Computer Vision va NLP', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('GD', 'Thiet ke My thuat So (Graphic & Digital Design)', 'Sang tao noi dung so, UI/UX, do hoa 3D va hoat hinh', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('IB', 'Kinh doanh Quoc te (International Business)', 'Nghiep vu thuong mai quoc te, logistics va quan tri chuoi cung ung', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('MC', 'Truyen thong Da phuong tien (Multimedia Communications)', 'Sang tao va san xuat truyen thong so, quang cao va quan he cong chung', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT DO NOTHING;

-- 3. Taxonomy.CourseNodes
INSERT INTO "Taxonomy"."CourseNodes" ("CourseCode", "CourseName", "Description", "CreditCount", "IsActive", "CreatedAt", "UpdatedAt")
VALUES 
    ('PRN211', 'Basic Cross-Platform Application Programming With .NET', 'Lap trinh ung dung da nen tang co ban voi C# va .NET Core', 3, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('PRN221', 'Advanced Cross-Platform Application Programming With .NET', 'Lap trinh ung dung da nen tang nang cao WPF, Blazor, Entity Framework Core', 3, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('PRN231', 'Building Cross-Platform RESTful Services With .NET', 'Xay dung microservices va RESTful API voi ASP.NET Core Web API', 3, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('CSD201', 'Data Structures and Algorithms', 'Cau truc du lieu va giai thuat nang cao', 3, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('PRF192', 'Programming Fundamentals', 'Nen tang lap trinh C co ban cho tan sinh vien', 3, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('PRO193', 'Object-Oriented Programming', 'Lap trinh huong doi tuong voi Java', 3, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('DBI202', 'Introduction to Databases', 'Co so du lieu quan he voi SQL Server va PostgreSQL', 3, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('SWP391', 'Software Development Project', 'Du an phat trien phan mem thuc te theo mo hinh Scrum', 3, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('SWJ391', 'Java Web Application Development Project', 'Du an xay dung ung dung Web voi Java Spring Boot', 3, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('SEP490', 'Software Engineering Capstone Project', 'Khoa luan tot nghiep nganh Ky thuat Phan mem', 10, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT DO NOTHING;

-- 4. Governance.GovernanceAccounts
INSERT INTO "Governance"."GovernanceAccounts" ("UserId", "GovernanceRole", "IsActive", "CreatedAt", "UpdatedAt")
VALUES 
    (1, 'ADMIN', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    (3, 'STUDENT', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    (4, 'ALUMNI', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    (5, 'COMMUNITYMODERATOR', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    (6, 'SCHOOLREPRESENTATIVE', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT DO NOTHING;

-- 5. Interaction.ReputationRules
INSERT INTO "Interaction"."ReputationRules" ("RuleCode", "RuleName", "EventType", "PointsDelta", "DailyLimit", "Description", "IsActive", "CreatedAt", "UpdatedAt")
VALUES 
    ('RULE_UPVOTE_RECEIVE', 'Nhan Upvote bai viet', 'POST_UPVOTE', 10, 200, 'Cong diem Karma khi cau hoi hoac bai thao luan duoc upvote', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('RULE_BEST_ANSWER', 'Dap an hay nhat (Best Answer)', 'BEST_ANSWER', 15, 150, 'Thuong Karma khi cau tra loi duoc tac gia chon la Best Answer', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('RULE_QUESTION_ASK', 'Dat cau hoi hoc tap', 'POST_QUESTION', 2, 20, 'Khuyen khich sinh vien dat cau hoi thao luan hoc thuat', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('RULE_MATERIAL_UPLOAD', 'Dong gop tai lieu hoc tap', 'UPLOAD_MATERIAL', 20, 200, 'Cong diem khi tai lieu slide/de thi duoc xac nhan hop le', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('RULE_FLAG_VALID', 'Bao cao vi pham chinh xac', 'REPORT_ACCEPTED', 5, 50, 'Thuong cho user bao cao noi dung xau doc hoac spam chinh xac', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('RULE_DOWNVOTE_RECEIVE', 'Bi downvote vi noi dung kem', 'POST_DOWNVOTE', -5, 50, 'Tru diem khi cau tra loi bi cong dong danh gia tieu cuc hoac spam', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT DO NOTHING;

-- 6. Interaction.Badges
INSERT INTO "Interaction"."Badges" ("BadgeCode", "BadgeName", "Description", "IconUrl", "CriteriaType", "CriteriaValue", "IsActive", "CreatedAt", "UpdatedAt")
VALUES 
    ('BADGE_SCHOLAR', 'Top Scholar FPT', 'Hoc gia FPT co hon 500 diem Karma hoc thuat', 'https://api.dicebear.com/7.x/identicon/svg?seed=scholar', 'KARMA_THRESHOLD', 500, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('BADGE_FIRST_QUESTION', 'First Inquiry', 'Dat cau hoi dau tien tren dien dan FHub', 'https://api.dicebear.com/7.x/identicon/svg?seed=inquiry', 'QUESTION_COUNT', 1, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('BADGE_HELPFUL_PEER', 'Helpful Peer', 'Co it nhat 10 Best Answers duoc cong nhan', 'https://api.dicebear.com/7.x/identicon/svg?seed=helpful', 'BEST_ANSWER_COUNT', 10, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('BADGE_MOD_HERO', 'Community Shield', 'Kiem duyet vien tich cuc giu gin van hoa FHub', 'https://api.dicebear.com/7.x/identicon/svg?seed=shield', 'MANUAL_AWARD', 1, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('BADGE_MATERIAL_CONTRIBUTOR', 'Resource Archivist', 'Dong gop tu 5 tai lieu hoc tap chat luong cao', 'https://api.dicebear.com/7.x/identicon/svg?seed=archivist', 'MATERIAL_COUNT', 5, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT DO NOTHING;

-- 7. Governance.SupportTickets
INSERT INTO "Governance"."SupportTickets" ("SubmitterAccountId", "TicketNumber", "Subject", "Category", "Description", "Priority", "Status", "CreatedAt", "UpdatedAt")
VALUES 
    (2, 'TKT-2026-001', 'Cannot access PRN211 course in Ho Chi Minh campus', 'ACADEMIC', 'Em can duoc cap quyen xem tai lieu mon PRN211 chuyen sang ky he.', 'HIGH', 'OPEN', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    (3, 'TKT-2026-002', 'Duplicate marketplace listing report', 'MARKETPLACE', 'Co 2 bai dang ban sach trung lap voi noi dung gay hieu lam.', 'MEDIUM', 'IN_PROGRESS', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    (4, 'TKT-2026-003', 'Karma points calculation error on Best Answer', 'ACCOUNT', 'Minh vua duoc tick Best Answer nhung diem chua nhay ngay tren profile.', 'LOW', 'WAITING', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    (2, 'TKT-2026-004', 'Yeu cau xac minh the sinh vien tot nghiep', 'VERIFICATION', 'Em da gui the sinh vien nhung chua nhan duoc badge Alumni xac thuc.', 'URGENT', 'OPEN', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT DO NOTHING;

-- 8. Governance.AuditLogs
INSERT INTO "Governance"."AuditLogs" ("ActorAccountId", "ActionType", "EntityType", "EntityId", "OldValues", "NewValues", "IpAddress", "UserAgent", "CreatedAt")
VALUES 
    (1, 'SYSTEM_INITIALIZE', 'Database', 1, NULL, '{"status":"ONLINE"}', '127.0.0.1', 'FHub Admin Console', CURRENT_TIMESTAMP - INTERVAL '2 hours'),
    (1, 'ROLE_ASSIGNED', 'UserAccount', 4, '{"role":"STUDENT"}', '{"role":"COMMUNITYMODERATOR"}', '127.0.0.1', 'FHub Admin Console', CURRENT_TIMESTAMP - INTERVAL '1 hour'),
    (1, 'TAXONOMY_SYNC', 'CourseNode', 1, NULL, '{"courses":["PRN211","PRN221","PRN231"]}', '127.0.0.1', 'FHub Admin Console', CURRENT_TIMESTAMP - INTERVAL '30 minutes')
ON CONFLICT DO NOTHING;
