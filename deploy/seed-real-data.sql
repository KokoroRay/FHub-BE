-- ============================================================================
-- PART 2: INITIAL & MASTER SEED DATA (IDENTITY, TAXONOMY, SATELLITE & MASTER DATA)
-- Aligned 100% with the 7 ERD Schemas & Catalog-Based Curricula
-- Safe to run multiple times (Idempotent via ON CONFLICT DO UPDATE)
-- ============================================================================

BEGIN;

-- ============================================================================
-- 1. SEED IDENTITY.ROLES (Only 3 Roles for Staff table)
-- ============================================================================
DELETE FROM "Identity"."Roles"
WHERE "RoleCode" NOT IN ('Admin', 'SchoolRepresentative', 'CommunityModerator')
  AND "RoleId" NOT IN (SELECT DISTINCT "RoleId" FROM "Identity"."Staff");

INSERT INTO "Identity"."Roles" (
    "RoleId", "RoleCode", "RoleName", "Description", "IsSystemRole", "IsActive", "CreatedAt", "UpdatedAt"
)
OVERRIDING SYSTEM VALUE
VALUES
    (1, 'Admin', 'Administrator', 'System Administrator with full access', TRUE, TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    (2, 'SchoolRepresentative', 'School Representative', 'FPT University School Representative', TRUE, TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    (3, 'CommunityModerator', 'Community Moderator', 'Community Content Moderator', TRUE, TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT ("RoleCode") DO UPDATE
SET "RoleName" = EXCLUDED."RoleName",
    "Description" = EXCLUDED."Description",
    "IsSystemRole" = TRUE,
    "IsActive" = TRUE,
    "UpdatedAt" = CURRENT_TIMESTAMP;

SELECT setval(
    pg_get_serial_sequence('"Identity"."Roles"', 'RoleId'),
    COALESCE((SELECT MAX("RoleId") FROM "Identity"."Roles"), 1),
    TRUE
);

-- ============================================================================
-- 2. SEED IDENTITY.STAFF (Admin, Admin 2FA, Moderator, SchoolRepresentative)
-- ============================================================================
DELETE FROM "Identity"."Users"
WHERE "NormalizedEmail" IN (
    'ADMIN@FHUB.COM.VN',
    'ADMIN2FA@FHUB.COM.VN',
    'MODERATOR@FHUB.COM.VN',
    'SCHOOLREP@FHUB.COM.VN'
);

INSERT INTO "Identity"."Staff" (
    "RoleId", "Email", "NormalizedEmail", "PasswordHash", "StaffCode",
    "EmailVerifiedAt", "VerificationStatus", "VerificationMethod", "VerifiedAt",
    "TwoFactorEnabled", "TwoFactorMethod", "TwoFactorSecretEncrypted",
    "AccountStatus", "CreatedAt", "UpdatedAt"
)
VALUES
    (
        (SELECT "RoleId" FROM "Identity"."Roles" WHERE "RoleCode" = 'Admin'),
        'admin@fhub.com.vn', 'ADMIN@FHUB.COM.VN',
        '100000.Z31iBZIK4pA7AVNmQhLRMA==.M6H8Mp8m+vN036+wwHyGt4WnRcSdDkjnBvmHJR+YLww=',
        'ADMIN001', CURRENT_TIMESTAMP, 'VERIFIED', 'SYSTEM_SEED', CURRENT_TIMESTAMP,
        FALSE, NULL, NULL,
        'ACTIVE', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    ),
    (
        (SELECT "RoleId" FROM "Identity"."Roles" WHERE "RoleCode" = 'Admin'),
        'admin2fa@fhub.com.vn', 'ADMIN2FA@FHUB.COM.VN',
        '100000.Z31iBZIK4pA7AVNmQhLRMA==.M6H8Mp8m+vN036+wwHyGt4WnRcSdDkjnBvmHJR+YLww=',
        'ADMIN002', CURRENT_TIMESTAMP, 'VERIFIED', 'SYSTEM_SEED', CURRENT_TIMESTAMP,
        TRUE, 'TOTP', 'JBSWY3DPEHPK3PXP',
        'ACTIVE', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    ),
    (
        (SELECT "RoleId" FROM "Identity"."Roles" WHERE "RoleCode" = 'CommunityModerator'),
        'moderator@fhub.com.vn', 'MODERATOR@FHUB.COM.VN',
        '100000.D6m7vBa8mFnhbVlyGS8m5Q==.82v5XTC6qCvRwKjPbmsK5WpnHXZYj5O/dVYTuKbHeTY=',
        'MOD001', CURRENT_TIMESTAMP, 'VERIFIED', 'SYSTEM_SEED', CURRENT_TIMESTAMP,
        FALSE, NULL, NULL,
        'ACTIVE', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    ),
    (
        (SELECT "RoleId" FROM "Identity"."Roles" WHERE "RoleCode" = 'SchoolRepresentative'),
        'schoolrep@fhub.com.vn', 'SCHOOLREP@FHUB.COM.VN',
        '100000.C8TguLv7XbAPhclrF+MjbA==.tEQ8lTexShywxMMoKCtVki69JUXQviapMsLjUlTxyGA=',
        'SCH001', CURRENT_TIMESTAMP, 'VERIFIED', 'SYSTEM_SEED', CURRENT_TIMESTAMP,
        FALSE, NULL, NULL,
        'ACTIVE', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    )
ON CONFLICT ("NormalizedEmail") DO UPDATE
SET "RoleId" = EXCLUDED."RoleId",
    "Email" = EXCLUDED."Email",
    "PasswordHash" = EXCLUDED."PasswordHash",
    "StaffCode" = EXCLUDED."StaffCode",
    "EmailVerifiedAt" = COALESCE("Identity"."Staff"."EmailVerifiedAt", CURRENT_TIMESTAMP),
    "VerificationStatus" = 'VERIFIED',
    "VerificationMethod" = 'SYSTEM_SEED',
    "VerifiedAt" = COALESCE("Identity"."Staff"."VerifiedAt", CURRENT_TIMESTAMP),
    "TwoFactorEnabled" = EXCLUDED."TwoFactorEnabled",
    "TwoFactorMethod" = EXCLUDED."TwoFactorMethod",
    "TwoFactorSecretEncrypted" = EXCLUDED."TwoFactorSecretEncrypted",
    "AccountStatus" = 'ACTIVE',
    "FailedLoginCount" = 0,
    "LockedUntil" = NULL,
    "DeletedAt" = NULL,
    "UpdatedAt" = CURRENT_TIMESTAMP;

-- ============================================================================
-- 3. SEED IDENTITY.USERS (Student & Alumni separated by AcademicStatus)
-- ============================================================================
INSERT INTO "Identity"."Users" (
    "Email", "NormalizedEmail", "PasswordHash", "StudentCode",
    "EmailVerifiedAt", "AcademicStatus", "VerificationStatus", "VerificationMethod", "VerifiedAt",
    "TwoFactorEnabled", "AccountStatus", "CreatedAt", "UpdatedAt"
)
VALUES
    (
        'student@fhub.com.vn', 'STUDENT@FHUB.COM.VN',
        '100000.hEZ9vyFyv4Q+2OrUPKgVWQ==.akNwhIWCfbqIBP+2ffFHvZvBDdChaRtDoL5lgFXXe34=',
        'HE163421', CURRENT_TIMESTAMP, 'STUDYING', 'VERIFIED', 'SYSTEM_SEED', CURRENT_TIMESTAMP,
        FALSE, 'ACTIVE', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    ),
    (
        'alumni@fhub.com.vn', 'ALUMNI@FHUB.COM.VN',
        '100000.6Hyi9gE3w2WtvLY+ZLAYhg==.3iLuPHgBviWgZmhIsZEwiuXFnDNuyIev2cRsqfgXWVE=',
        'HE140001', CURRENT_TIMESTAMP, 'ALUMNI', 'VERIFIED', 'SYSTEM_SEED', CURRENT_TIMESTAMP,
        FALSE, 'ACTIVE', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    )
ON CONFLICT ("NormalizedEmail") DO UPDATE
SET "Email" = EXCLUDED."Email",
    "PasswordHash" = EXCLUDED."PasswordHash",
    "StudentCode" = EXCLUDED."StudentCode",
    "EmailVerifiedAt" = COALESCE("Identity"."Users"."EmailVerifiedAt", CURRENT_TIMESTAMP),
    "AcademicStatus" = EXCLUDED."AcademicStatus",
    "VerificationStatus" = 'VERIFIED',
    "VerificationMethod" = 'SYSTEM_SEED',
    "VerifiedAt" = COALESCE("Identity"."Users"."VerifiedAt", CURRENT_TIMESTAMP),
    "AccountStatus" = 'ACTIVE',
    "FailedLoginCount" = 0,
    "LockedUntil" = NULL,
    "DeletedAt" = NULL,
    "UpdatedAt" = CURRENT_TIMESTAMP;

-- ============================================================================
-- 4. SEED TAXONOMY.CAMPUSES (5 Official FPT University Campuses - Clean UTF-8)
-- ============================================================================
INSERT INTO "Taxonomy"."Campuses" (
    "CampusCode", "CampusName", "Address", "City", "Description",
    "IsActive", "CreatedByStaffId", "UpdatedByStaffId", "CreatedAt", "UpdatedAt"
)
VALUES
    (
        'HN',
        'Trường Đại học FPT Phân hiệu Hà Nội',
        'Khu Giáo dục và Đào tạo – Khu Công nghệ cao Hòa Lạc, Km29 Đại lộ Thăng Long, Xã Hòa Lạc, TP. Hà Nội',
        'Hà Nội',
        'Cơ sở đào tạo Trường Đại học FPT tại Khu Công nghệ cao Hòa Lạc, Hà Nội.',
        TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    ),
    (
        'HCM',
        'Trường Đại học FPT Phân hiệu TP. Hồ Chí Minh',
        'Lô E2a-7, Đường D1, Khu Công nghệ cao, Phường Tăng Nhơn Phú, TP. Hồ Chí Minh',
        'TP. Hồ Chí Minh',
        'Cơ sở đào tạo Trường Đại học FPT tại Khu Công nghệ cao TP. Hồ Chí Minh.',
        TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    ),
    (
        'DN',
        'Trường Đại học FPT Phân hiệu Đà Nẵng',
        'Khu đô thị công nghệ FPT Đà Nẵng, Phường Ngũ Hành Sơn, TP. Đà Nẵng',
        'Đà Nẵng',
        'Cơ sở đào tạo Trường Đại học FPT tại Khu đô thị công nghệ FPT Đà Nẵng.',
        TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    ),
    (
        'CT',
        'Trường Đại học FPT Phân hiệu Cần Thơ',
        'Số 600, Đường Nguyễn Văn Cừ (nối dài), Phường An Bình, TP. Cần Thơ',
        'Cần Thơ',
        'Cơ sở đào tạo Trường Đại học FPT tại khu vực Đồng bằng sông Cửu Long (TP. Cần Thơ).',
        TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    ),
    (
        'QN',
        'Trường Đại học FPT Phân hiệu Quy Nhơn',
        'Khu đô thị mới An Phú Thịnh, Phường Quy Nhơn Đông, Tỉnh Gia Lai (TP. Quy Nhơn, Tỉnh Bình Định cũ)',
        'Quy Nhơn',
        'Cơ sở đào tạo Trường Đại học FPT tại Khu đô thị mới An Phú Thịnh, Quy Nhơn.',
        TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    )
ON CONFLICT ("CampusCode") DO UPDATE
SET "CampusName" = EXCLUDED."CampusName",
    "Address" = EXCLUDED."Address",
    "City" = EXCLUDED."City",
    "Description" = EXCLUDED."Description",
    "IsActive" = TRUE,
    "UpdatedByStaffId" = EXCLUDED."UpdatedByStaffId",
    "UpdatedAt" = CURRENT_TIMESTAMP;

-- ============================================================================
-- 5. SEED TAXONOMY.MAJORS (9 Official FPT University Majors - Clean UTF-8)
-- ============================================================================
INSERT INTO "Taxonomy"."Majors" (
    "MajorCode", "MajorName", "Description", "IsActive",
    "CreatedByStaffId", "UpdatedByStaffId", "CreatedAt", "UpdatedAt"
)
VALUES
    ('IT', 'Công nghệ thông tin', 'Mã ngành: 7480201 - Khối ngành Công nghệ thông tin và Phần mềm.', TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('CS', 'Khoa học máy tính', 'Mã ngành: 7480101 - Khối ngành Khoa học máy tính, Khoa học dữ liệu và An ninh mạng.', TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('BA', 'Quản trị kinh doanh', 'Mã ngành: 7340101 - Khối ngành Quản trị kinh doanh, Marketing, Tài chính và Dịch vụ.', TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('MC', 'Công nghệ truyền thông', 'Mã ngành: 7320106 - Khối ngành Truyền thông đa phương tiện và Quan hệ công chúng.', TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('LAW', 'Luật', 'Mã ngành: 7380101 - Khối ngành Luật kinh tế và Luật thương mại quốc tế.', TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('EN', 'Ngôn ngữ Anh', 'Mã ngành: 7220201 - Khối ngành Ngôn ngữ Anh và Tiếng Anh thương mại.', TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('JP', 'Ngôn ngữ Nhật', 'Mã ngành: 7220209 - Khối ngành Ngôn ngữ Nhật và Tiếng Nhật thương mại (Song ngữ Nhật - Anh).', TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('KR', 'Ngôn ngữ Hàn Quốc', 'Mã ngành: 7220210 - Khối ngành Ngôn ngữ Hàn Quốc và Tiếng Hàn thương mại (Song ngữ Hàn - Anh).', TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    ('CN', 'Ngôn ngữ Trung Quốc', 'Mã ngành: 7220204 - Khối ngành Ngôn ngữ Trung Quốc và Tiếng Trung thương mại (Song ngữ Trung - Anh).', TRUE,
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
ON CONFLICT ("MajorCode") DO UPDATE
SET "MajorName" = EXCLUDED."MajorName",
    "Description" = EXCLUDED."Description",
    "IsActive" = TRUE,
    "UpdatedByStaffId" = EXCLUDED."UpdatedByStaffId",
    "UpdatedAt" = CURRENT_TIMESTAMP;

-- ============================================================================
-- 6. SEED TAXONOMY.CAMPUSMAJORS (Link 5 Campuses x 9 Majors)
-- ============================================================================
INSERT INTO "Taxonomy"."CampusMajors" (
    "CampusId", "MajorId", "IsActive", "CreatedAt", "UpdatedAt"
)
SELECT
    c."CampusId",
    m."MajorId",
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
FROM "Taxonomy"."Campuses" c
CROSS JOIN "Taxonomy"."Majors" m
ON CONFLICT ("CampusId", "MajorId") DO UPDATE
SET "IsActive" = TRUE,
    "UpdatedAt" = CURRENT_TIMESTAMP;

-- ============================================================================
-- 7. SEED TAXONOMY.SPECIALIZATIONS (41 Official FPT Specializations - Clean UTF-8)
-- ============================================================================
WITH raw_specializations ("MajorCode", "SpecializationCode", "SpecializationName", "Description") AS (
    VALUES
        -- 1. Công nghệ thông tin (IT)
        ('IT', 'SE', 'Kỹ thuật phần mềm', 'Software Engineering - Phát triển, vận hành và kiến trúc hệ thống phần mềm.'),
        ('IT', 'AI', 'Trí tuệ nhân tạo', 'Artificial Intelligence - Nghiên cứu và phát triển các hệ thống AI, Machine Learning, Deep Learning.'),
        ('IT', 'IA', 'An toàn thông tin', 'Information Assurance - Bảo mật hệ thống, mạng máy tính và ứng dụng số.'),
        ('IT', 'IS', 'Hệ thống thông tin', 'Information Systems - Phân tích nghiệp vụ, quản trị dữ liệu và giải pháp ERP/Chuyển đổi số.'),
        ('IT', 'IC', 'Thiết kế vi mạch bán dẫn', 'Semiconductor IC Design - Thiết kế, kiểm thử và chế tạo chip bán dẫn.'),
        ('IT', 'AS', 'Công nghệ ô tô số', 'Digital Automotive Technology - Phần mềm nhúng và hệ thống điều khiển thông minh trên ô tô điện/tự hành.'),
        ('IT', 'DS', 'Khoa học dữ liệu ứng dụng', 'Applied Data Science - Khai phá dữ liệu lớn và phân tích dự báo ứng dụng.'),
        ('IT', 'GD', 'Thiết kế đồ họa và Mỹ thuật số', 'Graphic & Digital Art Design - Thiết kế UI/UX, hoạt hình 3D, Game Art và truyền thông thị giác.'),
        ('IT', 'RA', 'Robot và Trí tuệ nhân tạo', 'Robotics & AI - Thiết kế, điều khiển Robot thông minh (định hướng UAV & Humanoid).'),
        ('IT', 'IT', 'Công nghệ thông tin', 'Information Technology - Đào tạo toàn diện nền tảng công nghệ thông tin và phát triển ứng dụng.'),

        -- 2. Khoa học máy tính (CS)
        ('CS', 'CS-AI', 'Trí tuệ nhân tạo và Khoa học dữ liệu', 'AI & Data Science - Thuật toán máy tính chuyên sâu, mô hình học máy và phân tích dữ liệu lớn.'),
        ('CS', 'CS-SEC', 'An ninh mạng và An toàn số', 'Cybersecurity & Digital Safety - Phòng thủ mạng, điều tra số và bảo mật hạ tầng đám mây.'),

        -- 3. Quản trị kinh doanh (BA)
        ('BA', 'DM', 'Digital Marketing', 'Tiếp thị số, quảng cáo đa kênh, phân tích dữ liệu người dùng và chiến lược thương hiệu số.'),
        ('BA', 'IB', 'Kinh doanh quốc tế', 'International Business - Thương mại toàn cầu, xuất nhập khẩu và quản trị đa quốc gia.'),
        ('BA', 'EC', 'Thương mại điện tử', 'E-Commerce - Xây dựng, vận hành sàn thương mại điện tử và kinh doanh trên nền tảng số.'),
        ('BA', 'BBA', 'Quản trị kinh doanh', 'Business Administration - Quản trị chiến lược, vận hành doanh nghiệp và khởi nghiệp.'),
        ('BA', 'HM', 'Quản trị khách sạn', 'Hotel Management - Quản trị vận hành khách sạn, resort tiêu chuẩn quốc tế.'),
        ('BA', 'TM', 'Quản trị dịch vụ du lịch và lữ hành', 'Tourism & Travel Management - Thiết kế tour, điều hành lữ hành và điểm đến du lịch.'),
        ('BA', 'SCM', 'Logistics và Quản lý chuỗi cung ứng toàn cầu', 'Global Logistics & Supply Chain Management - Quản trị kho vận, mua hàng và chuỗi cung ứng quốc tế.'),
        ('BA', 'BA-DA', 'Phân tích kinh doanh', 'Business Analytics - Phân tích dữ liệu phục vụ ra quyết định quản trị và tối ưu hóa kinh doanh.'),
        ('BA', 'FIN', 'Công nghệ tài chính (Fintech)', 'Financial Technology - Ứng dụng công nghệ trong ngân hàng số, thanh toán và đầu tư tài chính.'),
        ('BA', 'CF', 'Tài chính doanh nghiệp', 'Corporate Finance - Quản trị nguồn vốn, đầu tư và phân tích tài chính doanh nghiệp.'),
        ('BA', 'SF', 'Tài chính thông minh', 'Smart Finance - Quản trị tài chính hiện đại kết hợp phân tích dữ liệu và công nghệ số.'),
        ('BA', 'BF', 'Tài chính ngân hàng', 'Banking & Finance - Nghiệp vụ ngân hàng thương mại, tín dụng và thị trường tài chính.'),
        ('BA', 'EEM', 'Quản trị giải trí và sự kiện', 'Entertainment & Event Management - Tổ chức sự kiện, quản trị dự án nghệ thuật và truyền thông giải trí.'),
        ('BA', 'CXM', 'Quản trị trải nghiệm khách hàng', 'Customer Experience Management - Thiết kế hành trình và tối ưu hóa dịch vụ khách hàng.'),
        ('BA', 'PM', 'Quản trị thu mua', 'Procurement Management - Quản trị chiến lược mua hàng, đấu thầu và nhà cung cấp.'),

        -- 4. Công nghệ truyền thông (MC)
        ('MC', 'MMC', 'Truyền thông đa phương tiện', 'Multimedia Communication - Sản xuất nội dung số, báo chí đa phương tiện và sáng tạo nghe nhìn.'),
        ('MC', 'PR', 'Quan hệ công chúng', 'Public Relations - Xây dựng hình ảnh tổ chức, truyền thông nội bộ và xử lý khủng hoảng truyền thông.'),
        ('MC', 'IMC', 'Truyền thông Marketing tích hợp', 'Integrated Marketing Communications - Hoạch định chiến dịch truyền thông tích hợp đa nền tảng.'),
        ('MC', 'BC', 'Truyền thông thương hiệu', 'Brand Communication - Chiến lược định vị và phát triển nội dung thương hiệu.'),

        -- 5. Luật (LAW)
        ('LAW', 'EL', 'Luật kinh tế', 'Economic Law - Pháp luật doanh nghiệp, đầu tư, hợp đồng và giải quyết tranh chấp kinh doanh.'),
        ('LAW', 'ITL', 'Luật thương mại quốc tế', 'International Trade Law - Pháp luật thương mại xuyên biên giới, sở hữu trí tuệ và trọng tài quốc tế.'),

        -- 6. Ngôn ngữ Anh (EN)
        ('EN', 'EN-GEN', 'Ngôn ngữ Anh', 'English Studies - Biên phiên dịch, ngôn ngữ học ứng dụng và giao tiếp quốc tế.'),
        ('EN', 'EN-BUS', 'Tiếng Anh thương mại', 'Business English - Tiếng Anh chuyên ngành kinh doanh, đàm phán và quản trị văn phòng quốc tế.'),

        -- 7. Ngôn ngữ Nhật (JP)
        ('JP', 'JP-GEN', 'Ngôn ngữ Nhật', 'Japanese Studies - Ngôn ngữ, văn hóa Nhật Bản và biên phiên dịch Việt - Nhật.'),
        ('JP', 'JP-BUS', 'Tiếng Nhật thương mại', 'Business Japanese - Song ngữ Nhật - Anh định hướng thương mại, CNTT và doanh nghiệp Nhật Bản.'),

        -- 8. Ngôn ngữ Hàn Quốc (KR)
        ('KR', 'KR-GEN', 'Ngôn ngữ Hàn Quốc', 'Korean Studies - Ngôn ngữ, văn hóa Hàn Quốc và biên phiên dịch Việt - Hàn.'),
        ('KR', 'KR-BUS', 'Tiếng Hàn thương mại', 'Business Korean - Song ngữ Hàn - Anh định hướng thương mại và quản trị doanh nghiệp Hàn Quốc.'),

        -- 9. Ngôn ngữ Trung Quốc (CN)
        ('CN', 'CN-GEN', 'Ngôn ngữ Trung Quốc', 'Chinese Studies - Ngôn ngữ, văn hóa Trung Hoa và biên phiên dịch Việt - Trung.'),
        ('CN', 'CN-BUS', 'Tiếng Trung thương mại', 'Business Chinese - Song ngữ Trung - Anh định hướng thương mại, xuất nhập khẩu và chuỗi cung ứng.')
)
INSERT INTO "Taxonomy"."Specializations" (
    "MajorId", "SpecializationCode", "SpecializationName", "Description",
    "IsActive", "CreatedByStaffId", "UpdatedByStaffId", "CreatedAt", "UpdatedAt"
)
SELECT
    m."MajorId",
    rs."SpecializationCode",
    rs."SpecializationName",
    rs."Description",
    TRUE,
    (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
    (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
FROM raw_specializations rs
INNER JOIN "Taxonomy"."Majors" m ON m."MajorCode" = rs."MajorCode"
ON CONFLICT ("MajorId", "SpecializationCode") DO UPDATE
SET "SpecializationName" = EXCLUDED."SpecializationName",
    "Description" = EXCLUDED."Description",
    "IsActive" = TRUE,
    "UpdatedByStaffId" = EXCLUDED."UpdatedByStaffId",
    "UpdatedAt" = CURRENT_TIMESTAMP;

-- ============================================================================
-- 8. SEED SATELLITE ACCOUNTS ACROSS MICROSERVICES (Clean UTF-8)
-- ============================================================================
INSERT INTO "Profile"."UserProfiles" (
    "UserId", "FullName", "DisplayName", "Bio",
    "CampusId", "MajorId", "SpecializationId",
    "CurrentSemester", "GraduationYear", "ProfileVisibility",
    "ShowVoteHistory", "ShowContributionHistory", "AllowSearchEngineIndexing",
    "CreatedAt", "UpdatedAt"
)
VALUES
    (
        (SELECT "UserId" FROM "Identity"."Users" WHERE "NormalizedEmail" = 'STUDENT@FHUB.COM.VN'),
        'Nguyễn Văn An',
        'An Nguyen (Student)',
        'Sinh viên chuyên ngành Kỹ thuật phần mềm tại Trường Đại học FPT.',
        (SELECT "CampusId" FROM "Taxonomy"."Campuses" WHERE "CampusCode" = 'HN'),
        (SELECT "MajorId" FROM "Taxonomy"."Majors" WHERE "MajorCode" = 'IT'),
        (SELECT s."SpecializationId" FROM "Taxonomy"."Specializations" s
         INNER JOIN "Taxonomy"."Majors" m ON m."MajorId" = s."MajorId"
         WHERE m."MajorCode" = 'IT' AND s."SpecializationCode" = 'SE'),
        6, 2026, 'PUBLIC', TRUE, TRUE, FALSE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    ),
    (
        (SELECT "UserId" FROM "Identity"."Users" WHERE "NormalizedEmail" = 'ALUMNI@FHUB.COM.VN'),
        'Trần Minh Hoàng',
        'Hoang Tran (Alumni)',
        'Cựu sinh viên Kỹ thuật phần mềm khóa 14 - Trường Đại học FPT.',
        (SELECT "CampusId" FROM "Taxonomy"."Campuses" WHERE "CampusCode" = 'HN'),
        (SELECT "MajorId" FROM "Taxonomy"."Majors" WHERE "MajorCode" = 'IT'),
        (SELECT s."SpecializationId" FROM "Taxonomy"."Specializations" s
         INNER JOIN "Taxonomy"."Majors" m ON m."MajorId" = s."MajorId"
         WHERE m."MajorCode" = 'IT' AND s."SpecializationCode" = 'SE'),
        9, 2022, 'PUBLIC', TRUE, TRUE, FALSE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    )
ON CONFLICT ("UserId") DO UPDATE
SET "FullName" = EXCLUDED."FullName",
    "DisplayName" = EXCLUDED."DisplayName",
    "Bio" = EXCLUDED."Bio",
    "CampusId" = EXCLUDED."CampusId",
    "MajorId" = EXCLUDED."MajorId",
    "SpecializationId" = EXCLUDED."SpecializationId",
    "CurrentSemester" = EXCLUDED."CurrentSemester",
    "GraduationYear" = EXCLUDED."GraduationYear",
    "UpdatedAt" = CURRENT_TIMESTAMP;

INSERT INTO "Interaction"."EngagementAccounts" (
    "UserId", "ReputationScore", "IsActive", "CreatedAt", "UpdatedAt"
)
SELECT
    u."UserId", 0, TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
FROM "Identity"."Users" u
WHERE u."NormalizedEmail" IN ('STUDENT@FHUB.COM.VN', 'ALUMNI@FHUB.COM.VN')
ON CONFLICT ("UserId") DO UPDATE
SET "IsActive" = TRUE,
    "UpdatedAt" = CURRENT_TIMESTAMP;

INSERT INTO "Governance"."GovernanceAccounts" (
    "StaffId", "IsActive", "CreatedAt", "UpdatedAt"
)
SELECT
    s."StaffId", TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
FROM "Identity"."Staff" s
WHERE s."NormalizedEmail" IN (
    'ADMIN@FHUB.COM.VN',
    'ADMIN2FA@FHUB.COM.VN',
    'MODERATOR@FHUB.COM.VN',
    'SCHOOLREP@FHUB.COM.VN'
)
ON CONFLICT ("StaffId") DO UPDATE
SET "IsActive" = TRUE,
    "UpdatedAt" = CURRENT_TIMESTAMP;

INSERT INTO "Communication"."CommunicationAccounts" (
    "UserId", "StaffId", "AllowDirectMessages", "EmailNotificationsEnabled",
    "PushNotificationsEnabled", "IsActive", "CreatedAt", "UpdatedAt"
)
SELECT
    u."UserId", NULL, TRUE, TRUE, TRUE, TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
FROM "Identity"."Users" u
WHERE u."NormalizedEmail" IN ('STUDENT@FHUB.COM.VN', 'ALUMNI@FHUB.COM.VN')
ON CONFLICT ("UserId") DO UPDATE
SET "IsActive" = TRUE,
    "UpdatedAt" = CURRENT_TIMESTAMP;

INSERT INTO "Communication"."CommunicationAccounts" (
    "UserId", "StaffId", "AllowDirectMessages", "EmailNotificationsEnabled",
    "PushNotificationsEnabled", "IsActive", "CreatedAt", "UpdatedAt"
)
SELECT
    NULL, s."StaffId", TRUE, TRUE, TRUE, TRUE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
FROM "Identity"."Staff" s
WHERE s."NormalizedEmail" IN (
    'ADMIN@FHUB.COM.VN',
    'ADMIN2FA@FHUB.COM.VN',
    'MODERATOR@FHUB.COM.VN',
    'SCHOOLREP@FHUB.COM.VN'
)
ON CONFLICT ("StaffId") DO UPDATE
SET "IsActive" = TRUE,
    "UpdatedAt" = CURRENT_TIMESTAMP;

-- ============================================================================
-- 9. SEED TAXONOMY.COURSE (1,148 Courses Mapped by Major & Specialization)
-- ============================================================================
CREATE TEMP TABLE IF NOT EXISTS temp_courses (
    "CourseCode" VARCHAR(30) NOT NULL PRIMARY KEY,
    "CourseName" VARCHAR(300) NOT NULL,
    "Description" VARCHAR(2000) NULL,
    "CreditCount" SMALLINT NULL,
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE,
    "FacultyCode" VARCHAR(20) NOT NULL,
    "MajorCode" VARCHAR(30) NOT NULL,
    "CourseScope" VARCHAR(30) NOT NULL,
    "RelatedMajors" VARCHAR(300) NOT NULL,
    "CourseCategory" VARCHAR(200) NOT NULL
);

TRUNCATE TABLE temp_courses;

INSERT INTO temp_courses ("CourseCode", "CourseName", "Description", "CreditCount", "IsActive", "FacultyCode", "MajorCode", "CourseScope", "RelatedMajors", "CourseCategory")
VALUES
-- === [IT] SE: Kỹ thuật phần mềm (70 môn) ===
    ('AAT301', 'Agile and Automation Testing', 'Kiểm thử tự động và linh hoạt', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('AGU301', 'Advanced Game Development with Unity', 'Phát triển game với Unity nâng cao', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('DWP301c', 'Web Development with Python', 'Phát triển Web với Python', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('FER201m', 'Front-End web development with React', 'Phát triển web Front-End với React', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('FER202', 'Front-End web development with React', 'Phát triển web Front-End với React', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('FGU301', 'Fundamental Game Development', 'Phát triển game cơ bản', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('GDC301', 'Game Design Fundamentals - From Concept to Creation', 'Thiết kế game cơ bản - Từ ý tưởng đến thực hiện', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('GNS301', 'Game Networking and Server Development', 'Mạng game và phát triển máy chủ game nâng cao', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('HCI201', 'Human Computer Interaction', 'Tương tác người máy', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('HSF301', 'Hibernate and Spring Framework', 'Hibernate and Spring Framework', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('HSF302', 'Working with Spring Framework', 'Làm việc với Spring Framework', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('LAB101', 'C Lab', 'C Lab', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('LAB211', 'OOP with Java Lab', 'Thực hành OOP với Java', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('LAB221', 'Desktop Java Lab', 'Desktop Java Lab', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('LAB231', 'Web Java Lab', 'Thực hành Web Java', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('MMA301', 'Multiplatform Mobile App Development', 'Phát triển ứng dụng di động đa nền tảng', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('MSS301', 'Microservices with Spring Cloud', 'Microservices với Spring Cloud', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('OAD301', 'Object-Oriented Analysis and Design', 'Phân tích & thiết kế hướng đối tượng', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRJ301', 'Java Web Application Development', 'Phát triển ứng dụng Java web', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRJ302', 'Java Web Application Development', 'Phát triển ứng dụng Java web', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRJ311', 'Desktop Java Applications', 'Desktop Java Applications', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRJ321', 'Java Web Application Development', 'Phát triển ứng dụng Java web', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRM391', 'Mobile Programming', 'Lập trình di động', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRM392', 'Mobile Programming', 'Lập trình di động', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRM393', 'Mobile Programming', 'Lập trình di động', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRN211', 'Basic Cross-Platform Application Programming With .NET', 'Lập trình ứng dụng đa nền tảng cơ bản với .NET', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRN212', 'Basic Cross-Platform Application Programming With .NET', 'Lập trình ứng dụng đa nền tảng cơ bản với .NET', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRN221', 'Advanced Cross-Platform Application Programming With .NET', 'Lập trình ứng dụng đa nền tảng nâng cao với .NET', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRN222', 'Advanced Cross-Platform Application Programming With .NET', 'Lập trình ứng dụng đa nền tảng nâng cao với .NET', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRN231', 'Building Cross-Platform Back-End Application With .NET', 'Xây dựng ứng dụng back-end với .NET', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRN232', 'Xây dựng ứng dụng back-end với With .NET', 'Building Cross-Platform Back-End Application With .NET', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRN292', 'C# and .NET', 'C# and .NET', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRO201', 'FRONT-END WEB DEVELOPMENT', 'FRONT-END WEB DEVELOPMENT', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRO201b', 'Front-end Web Development', 'Lập trình web động', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRO201c', 'Web Design for Everybody', 'Thiết kế web cho mọi người', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRO201x', 'Front-end Web Development', 'Lập trình web động', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRO202', 'Front-end Web Development', 'Phát triển Web Front-end', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRU211c', 'C# Programming and Unity', 'Lập trình C# và Unity', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRU211m', 'C# Programming and Unity', 'Lập trình C# và Unity', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRU212', 'C# Programming and Unity', 'Lập trình C# và Unity', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRU213', 'Game Programming with C#', 'Lập trình Game với C#', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PRU221m', 'Object-Oriented Programming for Unity Games', 'Lập trình hướng đối tượng cho Unity Games', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('PWD301', 'Python Web Development', 'Phát triển Web với Python', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SAD301', 'Server-Side Application Development', 'Phát triển Hệ thống Web phía Máy chủ', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SBA301', 'Integrate single page application with Spring Boot', 'Tích hợp ứng dụng trang đơn với Spring Boot', 6, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SDN301m', 'Server-Side development with NodeJS, Express, and MongoDB', 'Phát triển Server-Side với NodeJS, Express và MongoDB', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SDN302', 'Phát triển Server-Side với NodeJS, Express và MongoDB', 'Server-Side development with NodeJS, Express, and MongoDB', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SE_GRA_ELE', 'Graduation Elective - Software Engineering', 'Học phần lựa chọn Đồ án tốt nghiệp chuyên ngành Kỹ thuật phần mềm', 10, true, 'IT', 'SE', 'SE', 'SE,IT', 'Đồ án / Khóa luận tốt nghiệp Kỹ thuật phần mềm'),
    ('SEP490', 'SE Capstone Project', 'Đồ án tốt nghiệp KTPM', 10, true, 'IT', 'SE', 'SE', 'SE,IT', 'Đồ án / Khóa luận tốt nghiệp Kỹ thuật phần mềm'),
    ('SET490', 'SE Graduation Thesis', 'Khóa luận tốt nghiệp Kỹ thuật phần mềm', 10, true, 'IT', 'SE', 'SE', 'SE,IT', 'Đồ án / Khóa luận tốt nghiệp Kỹ thuật phần mềm'),
    ('SWC101', 'Software development process', 'Quy trình phát triển phần mềm', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWC201', 'Software Development Process', 'Quy trình phát triển phần mềm', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWC501', 'Software Development Process', 'Quy trình phát triển phần mềm', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWD391', 'SW Architecture and Design', 'Kiến trúc và Thiết kế phần mềm', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWD392', 'Software Architecture and Design', 'Kiến trúc và thiết kế phần mềm', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWE102', 'INTRODUCTION TO SOFTWARE ENGINEERING', 'INTRODUCTION TO SOFTWARE ENGINEERING', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWE201', 'Introduction to Software Engineering', 'Nhập môn kỹ thuật phần mềm', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWE201c', 'Introduction to Software Engineering', 'Nhập môn kĩ thuật phần mềm', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWE202c', 'Introduction to Software Engineering', 'Nhập môn kĩ thuật phần mềm', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWE203', 'Introduction to Software Engineering', 'Nhập môn kỹ thuật phần mềm', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWP391', 'Software development project', 'Dự án phát triển phần mềm', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWP490', 'Capstone Project', 'Đồ án tốt nghiệp (For IS, ES, BLC, ATM Specializations)', 10, true, 'IT', 'SE', 'SE', 'SE,IT', 'Đồ án / Khóa luận tốt nghiệp Kỹ thuật phần mềm'),
    ('SWP493', 'Capstone Project', 'Đồ án tốt nghiệp (For JS Specialization)', 10, true, 'IT', 'SE', 'SE', 'SE,IT', 'Đồ án / Khóa luận tốt nghiệp Kỹ thuật phần mềm'),
    ('SWR301', 'Software Requirements', 'Software Requirements', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWR302', 'Software Requirement', 'Yêu cầu phần mềm', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('SWT301', 'Software Testing', 'Kiểm thử phần mềm', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('WDP301', 'Web Development Project', 'Dự án phát triển Web', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('WEB201c', 'Web design', 'Web design', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('WED201c', 'Web Design', 'Thiết kế web', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    ('WED301', 'Developing Interactive Web Pages', 'Phát triển tương tác trên giao diện web', 3, true, 'IT', 'SE', 'SE', 'SE,IT,AS,IS', 'Chuyên ngành Kỹ thuật phần mềm (Web, Mobile, .NET, Java, Game, Testing)'),
    -- === [IT] AI: Trí tuệ nhân tạo (35 môn) ===
    ('AI17_GRA_ELE', 'Graduation Elective - Artificial Intelligence', 'Học phần lựa chọn Đồ án tốt nghiệp chuyên ngành Trí tuệ nhân tạo', 10, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Đồ án tốt nghiệp Trí tuệ nhân tạo'),
    ('AID301c', 'AI in Production', 'Thiết kế sản phẩm TTNT', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('AIG201', 'Artificial Intelligence', 'Trí tuệ nhân tạo', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('AIG201c', 'Artificial Intelligence', 'Trí tuệ nhân tạo', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('AIG201m', 'Artificial Intelligence', 'Trí tuệ nhân tạo', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('AIG202c', 'Artificial Intelligence', 'Trí tuệ nhân tạo', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('AIL301', 'Machine Learning', 'Học máy', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('AIL301b', 'Machine Learning', 'Học máy', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('AIL302', 'Machine Learning', 'Machine Learning', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('AIL302m', 'Machine Learning', 'Học máy', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('AIL303m', 'Machine Learning', 'Học máy', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('AIL304m', 'Machine Learning', 'Học máy', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('AIP391', 'AI programming project', 'Dự án lập trình TTNT', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('AIP490', 'AI Capstone Project', 'Đồ án tốt nghiệp TTNT', 10, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Đồ án tốt nghiệp Trí tuệ nhân tạo'),
    ('AIP491', 'Đồ án tốt nghiệp TTNT', 'AI Capstone Project', 10, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Đồ án tốt nghiệp Trí tuệ nhân tạo'),
    ('AIT301', 'AI with Tensorflow', 'AI với Tensorflow', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('APO201c', 'Advanced Python with OOP', 'Lập trình hướng đối tượng với Python', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('APO202', 'Advanced Python with OOP', 'Lập trình hướng đối tượng với Python', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('ASP391', 'Application Development Project with AI Integration', 'Dự án phát triển ứng dụng tích hợp AI', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('CPV301', 'Computer Vision', 'Thị giác máy tính', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('DAT301m', 'AI Development with TensorFlow', 'Phát triển UDTTNT với TensorFlow', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('DLP303m', 'DLP303m', 'DLP303m', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('DPL301m', 'Deep Learning', 'Học sâu', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('DPL302m', 'Deep Learning', 'Học sâu', 6, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('DPL303m', 'Deep Learning', 'Học sâu', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('IMP302', 'Image & Video processing', 'Xử lý hình ảnh và video', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('IMP302m', 'Image & Video Processing', 'Xử lý hình ảnh và Video', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('NLP301c', 'Natural Language Processing', 'Xử lý ngôn ngữ tự nhiên', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('PFP191', 'Programming Fundamentals with Python', 'Cơ sở lập trình với Python', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('PRP201', 'Python Programming', 'Lập trình Python', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('PRP201c', 'Python programming', 'Lập trình Python', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('REL301', 'Reinforcement Learning', 'Học tăng cường', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('REL301m', 'Reinforcement Learning', 'Học tăng cường', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('SLP301', 'Speech Processing', 'Xử lý tiếng nói', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    ('SLP301m', 'Speech Processing', 'Xử lý tiếng nói', 3, true, 'IT', 'AI', 'AI', 'AI,CS-AI,DS,RA', 'Chuyên ngành Trí tuệ nhân tạo, Học máy & Học sâu'),
    -- === [IT] IA: An toàn thông tin (34 môn) ===
    ('ASP301', 'Application Security', 'Bảo mật ứng dụng', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('AST301', 'Security Testing', 'Kiểm thử bảo mật', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('CRY302', 'Introduction to Applied Cryptography', 'Nhập môn mật mã ứng dụng', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('CRY302c', 'Introduction to Applied Cryptography', 'Mật mã ứng dụng', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('CRY303c', 'Applied Cryptography', 'Mật mã ứng dụng', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('DBS401', 'Database Security', 'An ninh cơ sở dữ liệu', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('HOD401', 'Ethical Hacking and Offensive Security', 'Thâm nhập thử và phòng thủ', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('HOD402', 'Ethical Hacking and Offensive Security', 'Thâm nhập thử và phòng thủ', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IA_ELE2', 'IA Elective 2_IA', 'Học phần lựa chọn 2', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC', 'Học phần tự chọn An toàn thông tin'),
    ('IA_ELE3', 'IA Elective 3', 'Học phần lựa chọn 3', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC', 'Học phần tự chọn An toàn thông tin'),
    ('IA_GRA_ELE', 'Graduation Elective for Information Assurance', 'Học phần lựa chọn Đồ án tốt nghiệp chuyên ngành An Toàn Thông Tin', 10, true, 'IT', 'IA', 'IA', 'IA,CS-SEC', 'Đồ án tốt nghiệp An toàn thông tin & An ninh mạng'),
    ('IAA202', 'Risk Management in Information Systems', 'Quản trị rủi ro trong hệ thống thông tin', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IAA301', 'Intelligence Analysis', 'Phân tích thông tin', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IAM302', 'Malware Analysis and Reverse Engineering', 'Phân tích mã độc và kỹ thuật dịch ngược', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IAM302t', 'Malware Analysis and Reverse Engineering', 'Phân tích mã độc và kỹ thuật dịch ngược', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IAO101', 'Information Assurance Overview', 'Nhập môn an toàn thông tin', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IAO201', 'Introduction to Information Assurance', 'Nhập môn an toàn thông tin', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IAO201c', 'Introduction to Information Assurance', 'Nhập môn an toàn thông tin', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IAO201c/IAO202', 'Introduction to Information Assurance', 'Nhập môn an toàn thông tin', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IAO202', 'Information Assurance Overview', 'Nhập môn An toàn thông tin', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IAP301', 'Policy Development in Information Assurance', 'Phát triển chính sách ATTT', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IAP490', 'IA Capstone Project', 'IA Capstone Project', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC', 'Đồ án tốt nghiệp An toàn thông tin & An ninh mạng'),
    ('IAP491', 'IA Capstone Project', 'Đồ án tốt nghiệp an toàn thông tin', 10, true, 'IT', 'IA', 'IA', 'IA,CS-SEC', 'Đồ án tốt nghiệp An toàn thông tin & An ninh mạng'),
    ('IAP491t', 'IA Graduation Project', 'Đồ án tốt nghiệp An Toàn Thông Tin', 10, true, 'IT', 'IA', 'IA', 'IA,CS-SEC', 'Đồ án tốt nghiệp An toàn thông tin & An ninh mạng'),
    ('IAP492', 'IA Graduation Project', 'Đồ án tốt nghiệp ATTT', 10, true, 'IT', 'IA', 'IA', 'IA,CS-SEC', 'Đồ án tốt nghiệp An toàn thông tin & An ninh mạng'),
    ('IAR401', 'Incident Response', 'Đối phó sự cố', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IAR401c', 'Incident Response', 'Đối phó sự cố', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('IAT491', 'Capstone Project (For IA Specializations)', 'Đồ án tốt nghiệp', 10, true, 'IT', 'IA', 'IA', 'IA,CS-SEC', 'Đồ án tốt nghiệp An toàn thông tin & An ninh mạng'),
    ('IAW301', 'Web Security', 'An ninh Web', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('ITE303', 'Cyber Law and IT Ethics', 'Luật không gian mạng và đạo đức CNTT', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('ITE303b', 'Cyber Law and IT Ethics', 'Luật không gian mạng và đạo đức CNTT', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('NWC302', 'Network Connectivity', 'Kết nối mạng', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('NWC303', 'Network Connectivity', 'Kết nối mạng', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    ('SPM401', 'Security Project Management', 'Quản trị dự án an toàn thông tin', 3, true, 'IT', 'IA', 'IA', 'IA,CS-SEC,SE,IT', 'Chuyên ngành An toàn thông tin (Information Assurance)'),
    -- === [IT] IS: Hệ thống thông tin (18 môn) ===
    ('DSO392', 'DevSecOps for Information Systems', 'Tích hợp DevSecOps cho Hệ thống thông tin', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('IMO301', 'IT Service Management and Operations', 'Quản lý và Vận hành Dịch vụ Công nghệ Thông tin', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('IMO301c', 'IT Service Management and Operations', 'Quản lý và Vận hành Dịch vụ Công nghệ Thông tin', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('IS_GRA_ELE', 'IS Capstone Project', 'Đồ án tốt nghiệp hệ thống thông tin', 10, true, 'IT', 'IS', 'IS', 'IS,SE,IT', 'Đồ án tốt nghiệp Hệ thống thông tin & SAP'),
    ('ISM302', 'Enterprise Resource Planning (ERP)', 'Lập kế hoạch nguồn lực doanh nghiệp', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('ISP392', 'Information System Programming Project', 'Dự án lập trình hệ thống thông tin', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('ISP490', 'IS Capstone Project', 'Đồ án tốt nghiệp hệ thống thông tin', 10, true, 'IT', 'IS', 'IS', 'IS,SE,IT', 'Đồ án tốt nghiệp Hệ thống thông tin & SAP'),
    ('ITA202', 'Management Information Systems', 'Hệ thống thông tin quản lý', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('ITA203c', 'Information system overview', 'Nhập môn hệ thống thông tin', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('ITA301', 'Information System Analysis and Design', 'Phân tích và thiết kế HTTT', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('KMS301', 'Knowledge management system', 'Hệ thống quản trị tri thức', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('MIS301', 'Management Information System', 'Hệ thống thông tin quản lý', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('SAP311', 'SAP General 1', 'Tổng quan về SAP 1', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('SAP312', 'ERP System: Concepts and practice with SAP', 'Hệ thống ERP: khái niệm và thực hành với SAP', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('SAP321', 'SAP General 2', 'Tổng quan về SAP 2', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('SAP331', 'SAP Configuration', 'Cấu hình SAP', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('SAP341', 'SAP Application Development with ABAP', 'Phát triển ứng dụng SAP với ABAP', 3, true, 'IT', 'IS', 'IS', 'IS,BA-DA,EC,IT,SE', 'Chuyên ngành Hệ thống thông tin, ERP/SAP & Chuyển đổi số'),
    ('SAP490', 'SAP Interdisciplinary Capstone Project', 'Đồ án liên ngành SAP', 10, true, 'IT', 'IS', 'IS', 'IS,SE,IT', 'Đồ án tốt nghiệp Hệ thống thông tin & SAP'),
    -- === [IT] IC: Thiết kế vi mạch bán dẫn (22 môn) ===
    ('ACD301', 'Analog Circuit Design', 'Thiết kế vi mạch tương tự', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('AIC301', 'Analog Ics', 'Thiết kế mạch tích hợp tương tự', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('CDP301', 'Circuit Design Project', 'Dự án thiết kế mạch', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('COS201', 'Communication System', 'Hệ thống truyền thông', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('DCD301', 'Digital Circuit Design', 'Thiết kế vi mạch số', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('DGT301', 'Digital Signal Processing', 'Xử lý tín hiệu số', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('DGT302', 'Digital Signal Processing', 'Xử lý tín hiệu số', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('DIC201', 'Digital Circuits', 'Kỹ thuật số', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('DIC301', 'Digital Ics', 'Thiết kế mạch tích hợp số', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('ECI101', 'Introduction to Electronic Components and Circuits', 'Nhập môn các linh kiện và mạch điện tử', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('EEI101', 'Introduction to Electrical-Electronics Engineering', 'Nhập môn kỹ thuật điện điện tử', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('ELC201', 'Electronic Circuits', 'Kỹ thuật mạch', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('EMF301', 'Electromagnetic Field Theory and Microwave Fundamental', 'Lý thuyết trường điện từ và siêu cao tần', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('EMF301c', 'Electromagnetic Field Theory and Microwave Fundamental', 'Lý thuyết trường điện từ và siêu cao tần', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('FAP201', 'FPGA Programming', 'Lập trình FPGA', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('IC_GRA_ELE', 'Graduation Elective for Integrated Circuit Design', 'Học phần lựa chọn Đồ án tốt nghiệp chuyên ngành TKVM', 10, true, 'IT', 'IC', 'IC', 'IC', 'Đồ án tốt nghiệp Thiết kế vi mạch bán dẫn'),
    ('ICI211', 'IC Design Introduction', 'Nhập môn Thiết Kế Vi Mạch', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('ICP401', 'IC Design Project', 'Dự án thiết kế mạch tích hợp', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('ICS301', 'IC Simulation Theory', 'Lý thuyết mô phỏng mạch tích hợp', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('ISO401', 'IC Synthesis and Optimization', 'Tối ưu hóa và tổng hợp mạch tích hợp', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('MIC301', 'Mixed-signal IC Design', 'Thiết kế mạch tích hợp tín hiệu hỗn hợp', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    ('SDI101m', 'Introduction to Semicondutor Devices', 'Nhập môn thiết kế bán dẫn', 3, true, 'IT', 'IC', 'IC', 'IC,RA,AS', 'Chuyên ngành Thiết kế vi mạch bán dẫn & Kỹ thuật điện tử'),
    -- === [IT] AS: Công nghệ ô tô số (18 môn) ===
    ('AAD305b', 'Final Project - Automotive Application Development', 'Đồ án cuối khóa - Lập trình ứng dụng Ô tô', 5, true, 'IT', 'AS', 'AS', 'AS', 'Đồ án tốt nghiệp Công nghệ ô tô số (Automotive)'),
    ('ACS201', 'Automotive Communication Systems', 'Hệ thống truyền thông trong ô tô', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('AEE301', 'Automobile electricity and electronic', 'Hệ thống điện và điện tử trên ô tô', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('AS_GRA_ELE', 'Graduation Elective for Automotive Software Engineering', 'Học phần lựa chọn Đồ án tốt nghiệp chuyên ngành Công nghệ ô tô số', 10, true, 'IT', 'AS', 'AS', 'AS', 'Đồ án tốt nghiệp Công nghệ ô tô số (Automotive)'),
    ('ASI101', 'Introduction to Automotive System', 'Nhập môn ôtô', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('ASP490', 'Capstone Project for ASE', 'Đồ án tốt nghiệp CNOS', 10, true, 'IT', 'AS', 'AS', 'AS', 'Đồ án tốt nghiệp Công nghệ ô tô số (Automotive)'),
    ('ATS301', 'Automotive Open System Architecture', 'Kiến trúc phần mềm ô tô', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('CAN301', 'Controller Area Network', 'Kết nối mạng CAN', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('CPP101b', 'Basic C++ Programming', 'Lập trình C++ cơ bản', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('CPP201b', 'Advanced C++ Programming', 'Lập trình C++ nâng cao', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('CQT201b', 'Create UI in C++ using Qt/QML', 'Xây dựng giao diện ứng dụng bằng QT/QML', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('FSA301', 'Functional Safety', 'An toàn và an ninh trên ô tô', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('IAD101b', 'Intro to Automotive Application Development', 'Giới thiệu về lập trình ứng dụng cho ôtô', 1, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('MSA201', 'Modeling and Simulation for Automotive Systems', 'Mô hình và mô phỏng', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('OCC301', 'Out-Car Connectivity', 'Liên kết thông minh ngoài xe', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('PAU301', 'Practice of AUTOSAR', 'Thực hành AUTOSAR', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('PCP291', 'C++ Programming', 'Lập trình C++', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    ('SPS301', 'Software & Programming Standards for Automotive System', 'Phần mềm & tiêu chuẩn lập trình ô tô', 3, true, 'IT', 'AS', 'AS', 'AS,RA,SE', 'Chuyên ngành Công nghệ ô tô số (Digital Automotive Technology)'),
    -- === [IT] DS: Khoa học dữ liệu ứng dụng (15 môn) ===
    ('ADA201c', 'AI in data analysis', 'Công nghệ AI trong phân tích dữ liệu', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('ADY201m', 'AI, DS with Python & SQL', 'TTNT và KHDL với Python và SQL', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('BDI302c', 'Big Data', 'Dữ liệu lớn', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('DBM301', 'Data Mining', 'Khai phá dữ liệu', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('DBM302m', 'Data Mining', 'Khai phá dữ liệu', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('DHV301', 'Data Handling and Visualization', 'Xử lý và Trực quan hóa Dữ liệu', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('DMT301', 'Data Mining with Tensorflow', 'Khai phá dữ liệu với Tensorflow', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('DSP391m', 'Data Science - Capstone Project', 'Dự án KHDL', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI', 'Dự án / Đồ án Khoa học dữ liệu ứng dụng'),
    ('DSR301m', 'Applied Data Science with R', 'Khoa học dữ liệu ứng dụng với R', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('MDS301', 'Machine Learning in Data Science', 'Học máy trong khoa học dữ liệu', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('PDS301m', 'Python for Applied Data Science', 'Lập trình Python cho khoa học dữ liệu ứng dụng', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('SEG301', 'Search Engines', 'Công cụ tìm kiếm', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('SEG301m', 'Search Engines', 'Công cụ tìm kiếm', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('TMG301', 'Text Mining', 'Khai thác văn bản', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    ('TMG301m', 'Text Mining', 'Khai thác văn bản', 3, true, 'IT', 'DS', 'DS', 'DS,CS-AI,AI,BA-DA', 'Chuyên ngành Khoa học dữ liệu ứng dụng & Khai phá dữ liệu lớn'),
    -- === [IT] GD: Thiết kế đồ họa và Mỹ thuật số (94 môn) ===
    ('2DP491', 'Digital project 2D', 'Dự án kỹ thuật số 2D', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('3DP491', 'Digital project 3D', 'Dự án kỹ thuật số 3D', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ADB201', 'Book Design & Printing Technology', 'Thiết kế sách và công nghệ in ấn', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ADE301', 'Exhibition Display & Event Design', 'Thiết kế cho sự kiện và triển lãm', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ADG301', 'Package Design', 'Thiết kế bao bì', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ADH301', 'Mobility Applications Design 1', 'Thiết kế ứng dụng cho các thiết bị di động 1', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ADI201', 'Brand Identity Design', 'Thiết kế nhận diện thương hiệu', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ADI202', 'Brand identity design', 'Thiết kế nhận diện thương hiệu', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ADM401', 'Mobility Application Design', 'Thiết kế ứng dụng cho các thiết bị di động', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ADP301', 'Packaging design', 'Thiết kế bao bì', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ADT401', 'Mobility Applications Design 2', 'Thiết kế ứng dụng cho các thiết bị di động 2', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('AET101', 'Aesthetic', 'Mỹ học đại cương', 2, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('AET102', 'Aesthetic', 'Mỹ học đại cương', 2, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('AET102c', 'Aesthetic', 'Mỹ học đại cương', 2, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('AFA201', 'Human Anatomy for Artist', 'Giải phẫu tạo hình', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('AFA201m', 'Human Anatomy the artist', 'Giải phẫu tạo hình', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('AGD301', 'INFORMATION GRAPHIC DESIGN', 'Thiết kế đồ họa thông tin', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('AMR401', '3D Modeling & Rigging', 'Xây dựng mô hình và tạo hệ thống khung xương trong môi trường 3D', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('AMR402', '3D Character Design', 'Thiết kế nhân vật 3D', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANA401', '3D Character Animation', 'Tạo chuyển động trong môi trường 3D', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANB401', 'Character Development', 'Tạo hình nhân vật hoạt hình', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANB402', 'Background design', 'Thiết kế phông nền hoạt hình', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANC301', 'Character Development', 'Tạo hình nhân vật hoạt hình', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANC302', 'Character Design', 'Thiết kế nhân vật', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANM301', '3D Modeling & Texturing', 'Xây dựng mô hình và tạo chất liệu trong môi trường 3D', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANM312', 'Visual tool 3D', 'Giới thiệu tính năng phần mềm 3D', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANM313', 'Visual tool 3D', 'Công cụ thiết kế 3D', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANM322', '3D Modeling & Shading', 'Xây dựng mô hình và tạo chất liệu trong môi trường 3D', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANO301', 'Visual development for digital design', 'Phát triển hình ảnh cho thiết kế kỹ thuật số', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANO301c', 'Visual development for digital design', 'Phát triển hình ảnh cho thiết kế kỹ thuật số', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANR401', 'Introduction to Rigging', 'Tạo khung xương và bộ điều khiển cho nhân vật', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANR402', '3D Rigging', 'Tạo khung xương và bộ điều khiển cho nhân vật', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANS201', 'Idea and script development', 'Phát triển ý tưởng và kịch bản', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANS301', 'Storyboarding', 'Thiết kế kịch bản phân cảnh hình ảnh', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANS391', 'Idea & Script Development', 'Phát triển ý tưởng và kịch bản', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANT401', 'Traditional Animation Principles', 'Thiết kế chuyển động hoạt hình', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('ANV301', 'Visual Development for Computer Animation', 'Visual Development for Computer Animation', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('BDI201', 'Brand Identity Design', 'Thiết kế nhận diện thương hiệu', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('CAD201', 'Water Color', 'Vẽ màu nước', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DGP201', 'Digital paiting', 'Vẽ kỹ thuật số', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DGT202', 'DIGITAL DESIGN', 'DIGITAL DESIGN', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DID301', 'Data visualization & Infographic design', 'Thiết kế đồ hoạ dữ liệu & thông tin', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DRD201', 'Drawing Speed drawing', 'Hình họa Vẽ tốc họa', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DRD204', 'Drawing Speed drawing', 'Hình họa Vẽ tốc họa', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DRP101', 'Drawing plaster stature portrait', 'Hình họa Vẽ đầu tượng, chân dung', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DRS101', 'Drawing - Form, still-life', 'Drawing - Form, still-life', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DRS102', 'Drawing - Form, still-life', 'Hình họa - Vẽ khối, tĩnh vật', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DTG102', 'Visual Design Tools', 'Công cụ thiết kế trực quan', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DTG111', 'Visual Design Tools 1', 'Công cụ thiết kế trực quan 1', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DTG121', 'Visual Design Tools 2', 'Công cụ thiết kế trực quan 2', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DTG302', 'Principles of Compositing', 'Thiết kế hình ảnh và âm thanh trong làm phim', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DTG303', 'Principles of animation', 'Nguyên lý chuyển động', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('DTG304', 'Principles of compositing', 'Thiết kế hình ảnh và âm thanh', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('GD_ELE1', 'Elective 1', 'Học phần lựa chọn 1', 3, true, 'IT', 'GD', 'GD', 'GD', 'Học phần tự chọn Thiết kế đồ họa và Mỹ thuật số'),
    ('GD_ELE1.1', 'Elective 1', 'Học phần lựa chọn 1', 3, true, 'IT', 'GD', 'GD', 'GD', 'Học phần tự chọn Thiết kế đồ họa và Mỹ thuật số'),
    ('GD_ELE2', 'Elective 2', 'Học phần lựa chọn 2', 3, true, 'IT', 'GD', 'GD', 'GD', 'Học phần tự chọn Thiết kế đồ họa và Mỹ thuật số'),
    ('GD_ELE2.1', 'Elective 2', 'Học phần lựa chọn 2', 3, true, 'IT', 'GD', 'GD', 'GD', 'Học phần tự chọn Thiết kế đồ họa và Mỹ thuật số'),
    ('GD_GRA_ELE', 'Graduation Elective for GD', 'Học phần lựa chọn tốt nghiệp chuyên ngành Thiết kế mỹ thuật số', 10, true, 'IT', 'GD', 'GD', 'GD', 'Đồ án tốt nghiệp Thiết kế đồ họa và Mỹ thuật số'),
    ('GD_GRA_ELE1.1', 'Graduation Elective for GD', 'Học phần lựa chọn tốt nghiệp chuyên ngành Thiết kế mỹ thuật số', 10, true, 'IT', 'GD', 'GD', 'GD', 'Đồ án tốt nghiệp Thiết kế đồ họa và Mỹ thuật số'),
    ('GDF101', 'Fundamental of Graphic design', 'Nguyên lý đồ hoạ cơ bản', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('GDF102', 'Fundamental of Graphic Design', 'Nguyên lý Đồ hoạ cơ bản', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('GDF201', 'Fundamental of Graphic design', 'Nguyên lý đồ hoạ cơ bản', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('GDP101', 'Applied Graphic Design', 'Thiết kế đồ họa ứng dụng', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('GDP491', 'Capstone Project Graphic Design', 'Đồ án tốt nghiệp Thiết kế mỹ thuật số', 10, true, 'IT', 'GD', 'GD', 'GD', 'Đồ án tốt nghiệp Thiết kế đồ họa và Mỹ thuật số'),
    ('GDP492', 'Capstone Project Graphic Design - Animation', 'Đồ án tốt nghiệp ngành Thiết kế mỹ thuật số - Hoạt hình', 10, true, 'IT', 'GD', 'GD', 'GD', 'Đồ án tốt nghiệp Thiết kế đồ họa và Mỹ thuật số'),
    ('GDP493', 'Capstone Project Graphic Design - Interaction', 'Đồ án tốt nghiệp ngành Thiết kế mỹ thuật số - Thiết kế tương tác', 10, true, 'IT', 'GD', 'GD', 'GD', 'Đồ án tốt nghiệp Thiết kế đồ họa và Mỹ thuật số'),
    ('GDP494', 'Capstone Project Graphic Design - Communication Design', 'Đồ án tốt nghiệp ngành Thiết kế mỹ thuật số - Thiết kế truyền thông', 10, true, 'IT', 'GD', 'GD', 'GD', 'Đồ án tốt nghiệp Thiết kế đồ họa và Mỹ thuật số'),
    ('GDP495', 'Capstone Project Graphic Design- Multimedia Communication Design', 'Đồ án tốt nghiệp ngành Thiết kế mỹ thuật số - Thiết kế truyền thông đa phương tiện', 10, true, 'IT', 'GD', 'GD', 'GD', 'Đồ án tốt nghiệp Thiết kế đồ họa và Mỹ thuật số'),
    ('HOA101', 'Art History', 'Lịch sử Mỹ thuật', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('HOA102', 'Art History', 'Lịch sử mỹ thuật Việt Nam & Thế giới', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('HOD102', 'Design history', 'Lịch sử thiết kế', 2, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('HOD102c', 'Design History', 'Lịch sử thiết kế', 2, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('IPD201', 'Icon & Pattern design', 'Thiết kế mẫu và biểu tượng', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('PFD201', 'Photography for Designer', 'Nhiếp ảnh', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('PFD202', 'Photography', 'Photography', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('PFL401', 'Portfolio Design', 'Thiết kế hồ sơ cá nhân', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('PST201', 'Perspective', 'Hình chiếu phối cảnh', 2, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('PST202', 'Perspective', 'Phối cảnh', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('RMD301', 'Research Methods in Designer', 'Phương pháp nghiên cứu khoa học cho người thiết kế', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('SCC201', 'Science of color', 'Khoa học màu sắc', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('TPG202', 'Typography 1', 'Typography 1', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('TPG203', 'Basic typography & Layout', 'Đồ họa chữ và bố cục cơ bản', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('TPG301', 'Typography & E-publication (Typography & E-publication)', 'Nghệ thuật Đồ hoạ chữ 2', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('TPG302', 'Typography & E-publication Design', 'Đồ họa chữ và thiết kế ấn bản điện tử', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('VCM201', 'Nguyên lý thị giác', 'Visual Communication', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('VCM202', 'Visual Communication', 'Nguyên lý thị giác', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('WDL202', 'Web Design 1', 'Thiết kế giao diện WEB', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('WDL301', 'Web Design 1', 'Thiết kế web 1', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('WDT401', 'Web Design 2', 'Thiết kế Web', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('WDU201', 'Principles of UX', 'Nguyên lý thiết kế trải nghiệm người dùng', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('WDU202', 'Principles of UX', 'Nguyên lý thiết kế trải nghiệm người dùng', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('WDU202c', 'UI/UX Design', 'Thiết kế trải nghiệm người dùng', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('WDU203c', 'UI/UX Design', 'Thiết kế trải nghiệm người dùng', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    ('WIR201', 'Interaction design', 'Thiết kế tương tác', 3, true, 'IT', 'GD', 'GD', 'GD,MMC', 'Cơ sở & Chuyên ngành Thiết kế đồ họa, Hoạt hình 3D & UI/UX'),
    -- === [IT] RA: Robot và Trí tuệ nhân tạo (20 môn) ===
    ('AUR301', 'Autonomous Robotics', 'Công nghệ Robot tự hành', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('EBS211', 'Embedded Systems', 'Hệ thống nhúng', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('EBS311', 'Advanced Embedded Systems', 'Hệ thống nhúng nâng cao', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('ESP301m', 'Microcontroller & embedded system programming', 'Lập trình vi điều khiển và nhúng', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('IOA311', 'IoT for Agriculture', 'IoT cho nông nghiệp', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('IOA321', 'AI and IoT for Agriculture', 'AI và IoT cho nông nghiệp', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('IOA391', 'IoT project for Agriculture', 'Dự án IoT cho nông nghiệp', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('IOC311', 'Smart City', 'Thành phố thông minh', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('IOC321', 'IoT for Smart City', 'IoT cho thành phố thông minh', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('IOC391', 'IoT Project for Smart City', 'Dự án IoT cho thành phố thông minh', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('IOP391', 'IoT application development project', 'Dự án phát triển ứng dụng IoT', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('IOT101', 'Internet of Things', 'Internet vạn vật', 1, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('IOT101b', 'Introduction to Internet of Things', 'Internet vạn vật', 1, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('IOT102', 'Internet of Things', 'Internet vạn vật', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('MCE201', 'Measurement and Control Engineering', 'Kỹ thuật đo lường và điều khiển', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('MCP201', 'Microcontroller Programming', 'Lập trình Vi Điều Khiển', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('MIP201', 'Microcontroller Programming', 'Lập trình vi điều khiển', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('PCI201', 'Peripheral Control & Interfacing', 'Điều khiển và ghép nối thiết bị ngoại vi', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('PEB301', 'Practice of Embedded System', 'Thực hành hệ thống nhúng', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    ('SST301', 'Sensor Technology', 'Công nghệ cảm biến', 3, true, 'IT', 'RA', 'RA', 'RA,AS,IC,AI,SE,IT', 'Chuyên ngành Robot & Trí tuệ nhân tạo, Hệ thống nhúng & IoT'),
    -- === [IT] IT: Công nghệ thông tin (42 môn) ===
    ('CEA201', 'Computer Organization and Architecture', 'Tổ chức và Kiến trúc máy tính', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('CEA201b', 'Computer Organization and Architecture', 'Tổ chức và Kiến trúc máy tính', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('CSD201', 'Data Structures and Algorithms', 'Cấu trúc dữ liệu và giải thuật', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('CSD201b', 'Data Structures and Algorithms', 'Cấu trúc dữ liệu và giải thuật', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('CSD202', 'Data structures and algorithms (C++)', 'Cấu trúc dữ liệu và giải thuật (C++)', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('CSI101', 'Connecting to Computer Science', 'Connecting to Computer Science', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('CSI101b', 'Introduction to Computer Science', 'Nhập môn khoa học máy tính', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('CSI101x', 'Introduction to Computer Science', 'Nhập môn khoa học máy tính', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('CSI104', 'Introduction to Computer Science', 'Nhập môn khoa học máy tính', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('CSI105', 'Introduction to Computer Science', 'Nhập môn khoa học máy tính', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('CSI106', 'Introduction to Computer Science', 'Nhập môn khoa học máy tính', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('DBI202', 'Introduction to Databases', 'Các hệ cơ sở dữ liệu', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('EDT202c', 'Emerging Digital Technologies', 'Công nghệ số mới nổi', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('IT_ELE2', 'IT Elective 2', 'IT Học phần lựa chọn 2', 3, true, 'IT', 'IT', 'IT', 'IT,SE', 'Học phần tự chọn Công nghệ thông tin'),
    ('IT_GRA_ELE', 'Graduation Elective for Information Technology', 'Học phần lựa chọn Đồ án tốt nghiệp chuyên ngành CNTT', 10, true, 'IT', 'IT', 'IT', 'IT,SE,IS,AI,IA', 'Đồ án tốt nghiệp Công nghệ thông tin'),
    ('ITE302', 'Ethics in Information technology', 'Đạo đức trong CNTT', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('ITE302b', 'Ethics in IT', 'Đạo đức trong CNTT', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('ITE302c', 'Ethics in IT', 'Đạo đức trong CNTT', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('ITE303c', 'Ethics in IT', 'Đạo đức trong CNTT', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('ITI101c', 'Introduction to Information Technology', 'Nhập môn CNTT', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('LOS201', 'Linux and Open Source Platform', 'Nền tảng mã nguồn mở và Linux', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('MAD101', 'Discrete mathematics', 'Toán rời rạc', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('MAE101', 'Mathematics for Engineering', 'Toán cho ngành kỹ thuật', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('MAS291', 'Statistics & Probability', 'Xác suất thống kê', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('NWC202', 'Computer Networking', 'Mạng máy tính', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('NWC203', 'Computer Networking', 'Mạng máy tính', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('NWC203c', 'Computer Networking', 'Mạng máy tính', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('NWC203c/NWC204', 'Computer Networking', 'Mạng máy tính', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('NWC204', 'Computer Networking', 'Mạng máy tính', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('OSG202', 'Operating Systems', 'Hệ điều hành', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('OSG203', 'Operating System_Hệ điều hành', 'Operating System_Hệ điều hành', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('OSG20x', 'Operating System', 'Hệ điều hành', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('PIT490', 'Inter-IT Graduation Project', 'Đồ án tốt nghiệp liên chuyên ngành Công nghệ thông tin', 10, true, 'IT', 'IT', 'IT', 'IT,SE,IS,AI,IA', 'Đồ án tốt nghiệp Công nghệ thông tin'),
    ('PMG201c', 'Project Management', 'Quản trị dự án', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('PMG202c', 'Project management', 'Quản trị dự án', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('PRC391', 'Cloud Computing', 'Điện toán đám mây', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('PRC391c', 'Cloud Computing', 'Điện toán đám mây', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('PRC392c', 'Cloud Computing', 'Điện toán đám mây', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('PRF192', 'Programming Fundamentals', 'Cơ sở lập trình', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('PRF193', 'Programming Fundamentals', 'Cơ sở lập trình', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('PRO192', 'Object-Oriented Programming', 'Lập trình hướng đối tượng', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    ('PRS301', 'System programming', 'System programming', 3, true, 'IT', 'IT', 'IT', 'IT,SE,AI,IA,IS,IC,AS,DS,RA,CS-AI,CS-SEC', 'Cơ sở khối ngành Công nghệ thông tin & Khoa học máy tính'),
    -- === [CS] CS-AI: Trí tuệ nhân tạo và Khoa học dữ liệu (11 môn) ===
    ('AIH301m', 'AI in Healthcare', 'Ứng dụng TTNT trong chăm sóc sức khỏe', 3, true, 'CS', 'CS-AI', 'CS-AI', 'CS-AI,AI,DS,RA', 'Chuyên ngành Khoa học máy tính - Trí tuệ nhân tạo & Khoa học dữ liệu'),
    ('AIM301m', 'AI for Medicine', 'Ứng dụng TTNT cho y học', 3, true, 'CS', 'CS-AI', 'CS-AI', 'CS-AI,AI,DS,RA', 'Chuyên ngành Khoa học máy tính - Trí tuệ nhân tạo & Khoa học dữ liệu'),
    ('ASL391', 'AI Software Lifecycle: MLOps, LLMOps, Safety & Secure Engineering', 'Vòng đời phần mềm AI: MLOps, LLMOps và Kỹ thuật An toàn – Bảo mật', 3, true, 'CS', 'CS-AI', 'CS-AI', 'CS-AI,AI,DS,RA', 'Chuyên ngành Khoa học máy tính - Trí tuệ nhân tạo & Khoa học dữ liệu'),
    ('ASR301c', 'AI for Scientific Research', 'TTNT cho Nghiên cứu khoa học', 3, true, 'CS', 'CS-AI', 'CS-AI', 'CS-AI,AI,DS,RA', 'Chuyên ngành Khoa học máy tính - Trí tuệ nhân tạo & Khoa học dữ liệu'),
    ('ATC201', 'Automata Theory and Computational Complexity', 'Lý thuyết máy tự động và tính toán phức tạp', 3, true, 'CS', 'CS-AI', 'CS-AI', 'CS-AI,AI,DS,RA', 'Chuyên ngành Khoa học máy tính - Trí tuệ nhân tạo & Khoa học dữ liệu'),
    ('CSD203', 'Data Structures and Algorithm with Python', 'Cấu trúc dữ liệu và giải thuật với Python', 3, true, 'CS', 'CS-AI', 'CS-AI', 'CS-AI,AI,DS,RA', 'Chuyên ngành Khoa học máy tính - Trí tuệ nhân tạo & Khoa học dữ liệu'),
    ('DAP391m', 'AI-DS Project', 'Dự án TTNT-KHDL', 3, true, 'CS', 'CS-AI', 'CS-AI', 'CS-AI,AI,DS,RA', 'Chuyên ngành Khoa học máy tính - Trí tuệ nhân tạo & Khoa học dữ liệu'),
    ('MAA102', 'Linear Algebra', 'Đại số tuyến tính', 3, true, 'CS', 'CS-AI', 'CS-AI', 'CS-AI,AI,DS,RA', 'Chuyên ngành Khoa học máy tính - Trí tuệ nhân tạo & Khoa học dữ liệu'),
    ('MAC103', 'Calculus', 'Giải tích', 3, true, 'CS', 'CS-AI', 'CS-AI', 'CS-AI,AI,DS,RA', 'Chuyên ngành Khoa học máy tính - Trí tuệ nhân tạo & Khoa học dữ liệu'),
    ('MAI391', 'Mathematics for Machine Learning', 'Toán cho học máy', 3, true, 'CS', 'CS-AI', 'CS-AI', 'CS-AI,AI,DS,RA', 'Chuyên ngành Khoa học máy tính - Trí tuệ nhân tạo & Khoa học dữ liệu'),
    ('MAN201', 'Numerical Methods', 'Phương pháp tính', 3, true, 'CS', 'CS-AI', 'CS-AI', 'CS-AI,AI,DS,RA', 'Chuyên ngành Khoa học máy tính - Trí tuệ nhân tạo & Khoa học dữ liệu'),
    -- === [CS] CS-SEC: An ninh mạng và An toàn số (12 môn) ===
    ('AIC211', 'AI for Cyber Security', 'Trí tuệ nhân tạo cho An ninh mạng', 3, true, 'CS', 'CS-SEC', 'CS-SEC', 'CS-SEC,IA,IT', 'Chuyên ngành An ninh mạng và An toàn số & Bảo mật hạ tầng/Cloud'),
    ('AIS201', 'Artificial Intelligence for Cybersecurity', 'Cơ sở trí tuệ nhân tạo cho an ninh mạng', 3, true, 'CS', 'CS-SEC', 'CS-SEC', 'CS-SEC,IA,IT', 'Chuyên ngành An ninh mạng và An toàn số & Bảo mật hạ tầng/Cloud'),
    ('CES202', 'System Support and Trouble Shooting', 'Hỗ trợ hệ thống và khắc phục sự cố', 3, true, 'CS', 'CS-SEC', 'CS-SEC', 'CS-SEC,IA,IT', 'Chuyên ngành An ninh mạng và An toàn số & Bảo mật hạ tầng/Cloud'),
    ('CSR301', 'Cloud Computing Security', 'Bảo mật điện toán đám mây', 3, true, 'CS', 'CS-SEC', 'CS-SEC', 'CS-SEC,IA,IT', 'Chuyên ngành An ninh mạng và An toàn số & Bảo mật hạ tầng/Cloud'),
    ('DMS401', 'Applied Data Mining for Information assurance', 'Ứng dụng khai phá dữ liệu trong an toàn thông tin', 3, true, 'CS', 'CS-SEC', 'CS-SEC', 'CS-SEC,IA,IT', 'Chuyên ngành An ninh mạng và An toàn số & Bảo mật hạ tầng/Cloud'),
    ('DSO391', 'DevSecOps for Cloud', 'Tích hợp DevSecOps cho Cloud', 3, true, 'CS', 'CS-SEC', 'CS-SEC', 'CS-SEC,IA,IT', 'Chuyên ngành An ninh mạng và An toàn số & Bảo mật hạ tầng/Cloud'),
    ('FRS301', 'Digital Forensics', 'Điều tra số', 3, true, 'CS', 'CS-SEC', 'CS-SEC', 'CS-SEC,IA,IT', 'Chuyên ngành An ninh mạng và An toàn số & Bảo mật hạ tầng/Cloud'),
    ('FRS401', 'Network Forensics', 'Điều tra mạng', 3, true, 'CS', 'CS-SEC', 'CS-SEC', 'CS-SEC,IA,IT', 'Chuyên ngành An ninh mạng và An toàn số & Bảo mật hạ tầng/Cloud'),
    ('FRS401c', 'Network Forensics', 'Điều tra mạng', 3, true, 'CS', 'CS-SEC', 'CS-SEC', 'CS-SEC,IA,IT', 'Chuyên ngành An ninh mạng và An toàn số & Bảo mật hạ tầng/Cloud'),
    ('IOS301', 'IoT Security', 'Bảo mật IoT', 3, true, 'CS', 'CS-SEC', 'CS-SEC', 'CS-SEC,IA,IT', 'Chuyên ngành An ninh mạng và An toàn số & Bảo mật hạ tầng/Cloud'),
    ('OSP201', 'Open Source Platform and Network Administration', 'Hệ thống nguồn mở và quản trị mạng', 3, true, 'CS', 'CS-SEC', 'CS-SEC', 'CS-SEC,IA,IT', 'Chuyên ngành An ninh mạng và An toàn số & Bảo mật hạ tầng/Cloud'),
    ('SIF201', 'System Infrastructure Fundamentals', 'Cơ sở Hạ tầng Hệ thống', 3, true, 'CS', 'CS-SEC', 'CS-SEC', 'CS-SEC,IA,IT', 'Chuyên ngành An ninh mạng và An toàn số & Bảo mật hạ tầng/Cloud'),
    -- === [BA] DM: Digital Marketing (30 môn) ===
    ('ADS301', 'Google ads and SEO', 'Good ads và SEO', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('ADS301m', 'Google ads and SEO', 'Google ads and SEO', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('DMA301m', 'Digital Marketing Analytics', 'Phân tích marketing số', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('DMA302m', 'Digital Marketing Analytics', 'Phân tích marketing số', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('DMS301m', 'Digital Marketing Strategy', 'Chiến lược marketing số', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('DMS302m', 'Digital Marketing Strategy', 'Chiến lược marketing số', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('GRM491', 'Graduation Thesis – Marketing', 'Khóa luận tốt nghiệp Marketing', 10, true, 'BA', 'DM', 'DM', 'DM,IMC,BC,EC', 'Khóa luận tốt nghiệp Digital Marketing'),
    ('KBU03', 'Học kỳ nước ngoài Marketing - HK3', 'Học kỳ nước ngoài Marketing - HK3', 3, true, 'BA', 'DM', 'DM', 'DM,BBA,IMC', 'Học kỳ nước ngoài chuyên ngành Marketing'),
    ('MKC201m', 'Content Marketing', 'Marketing Nội dung', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKI201', 'International Marketing', 'MKI201', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKI201c', 'International Marketing', 'Marketing quốc tế', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKT_ELE', 'Graduation Elective - Marketing', 'Graduation Elective - Marketing', 10, true, 'BA', 'DM', 'DM', 'DM,IMC,BC,EC', 'Khóa luận tốt nghiệp Digital Marketing'),
    ('MKT_GRA_ELE', 'Graduation Elective - Digital Marketing', 'Khóa luận tốt nghiệp', 10, true, 'BA', 'DM', 'DM', 'DM,IMC,BC,EC', 'Khóa luận tốt nghiệp Digital Marketing'),
    ('MKT201', 'Consumer Behavior', 'Hành vi người tiêu dùng', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKT204', 'International Marketing', 'Marketing quốc tế', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKT205', 'International Marketing', 'Marketing quốc tế', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKT205c', 'International Marketing', 'Marketing Quốc tế', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKT208c', 'Social media marketing', 'Marketing mạng xã hội', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKT209m', 'Content marketing', 'Marketing nội dung', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKT301', 'Marketing Research', 'Nghiên cứu Marketing', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKT308', 'Digital Marketing', 'Marketing số', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKT318', 'DIGITAL MARKETING 1', 'Marketing số 1', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKT318m', 'Digital marketing 1', 'Marketing số 1', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKT328', 'Digital marketing 2', 'Digital marketing 2', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MKT328m', 'Digital marketing 2', 'Marketing số 2', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MMG301', 'Marketing Management', 'Quản trị Marketing', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('MSM201c', 'Meta social media marketing Management', 'Quản trị chiến dịch tiếp thị truyền thông xã hội toàn diện', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('SAL301', 'Professional Selling and Management', 'Kỹ năng bán hàng chuyên nghiệp', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('SEO201c', 'Search Engine Optimization', 'Tối ưu hóa công cụ tìm kiếm', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    ('SMG301', 'Sales Management', 'Quản trị bán hàng', 3, true, 'BA', 'DM', 'DM', 'DM,EC,IMC,BC,BBA,CXM', 'Chuyên ngành Digital Marketing & Quản trị Marketing'),
    -- === [BA] IB: Kinh doanh quốc tế (23 môn) ===
    ('CCC101', 'Cross Culture Communication', 'Giao thoa văn hóa', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('ECC301c', 'Cross-cultural Communication', 'Giao tiếp trong môi trường đa văn hoá', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('ECC302c', 'Cross-cultural Communication', 'Giao tiếp trong môi trường đa văn hoá', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('ECO201', 'International Economics', 'Kinh tế Quốc tế', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('ECO203m', 'International Economics Relations', 'Quan hệ kinh tế quốc tế', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('GLI202', 'International Trade', 'Thương mại quốc tế', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('GRA496', 'Graduation Thesis (For International Business)', 'Khóa luận tốt nghiệp', 5, true, 'BA', 'IB', 'IB', 'IB,SCM', 'Khóa luận tốt nghiệp Kinh doanh quốc tế'),
    ('GRI491', 'Graduation Thesis (For International Business)', 'Khóa luận tốt nghiệp về kinh doanh quốc tế', 10, true, 'BA', 'IB', 'IB', 'IB,SCM', 'Khóa luận tốt nghiệp Kinh doanh quốc tế'),
    ('IB_ELE', 'Graduation Elective - International Business', 'Khóa luận tốt nghiệp _ Kinh doanh quốc tế', 10, true, 'BA', 'IB', 'IB', 'IB,SCM', 'Khóa luận tốt nghiệp Kinh doanh quốc tế'),
    ('IB_GRA_ELE', 'Graduation Elective - International Business', 'Khóa luận tốt nghiệp', 10, true, 'BA', 'IB', 'IB', 'IB,SCM', 'Khóa luận tốt nghiệp Kinh doanh quốc tế'),
    ('IBC201', 'Cross Cultural Management and Negotiation', 'Quản trị và đàm phán trong môi trường đa văn hóa', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('IBC202c', 'Cross Cultural Management', 'Quản trị trong môi trường đa văn hóa', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('IBF301', 'International Finance', 'Tài chính Quốc tế', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('IBI101', 'Introduction to International Business', 'Nhập môn kinh doanh quốc tế', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('IBS301m', 'International Business Strategy', 'Chiến lược kinh doanh quốc tế', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('IEI301', 'Import Export', 'Xuất nhập khẩu', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('IIP301', 'International Payment', 'Thanh toán quốc tế', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('IIV301', 'International investment', 'Đầu tư quốc tế', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('IMA301', 'International M&A', 'Mua bán và sáp nhập quốc tế', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('IOM201', 'International Operation Management', 'Quản lý vận hành quốc tế', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('LAW201c', 'International Business Law', 'Luật kinh doanh quốc tế', 3, true, 'BA', 'IB', 'IB', 'IB,ITL,EL,SCM', 'Chuyên ngành Kinh doanh quốc tế & Luật thương mại quốc tế'),
    ('SSN301', 'Negotiation', 'Kỹ năng đàm phán', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    ('SSN302', 'Negotiation', 'Đàm phán', 3, true, 'BA', 'IB', 'IB', 'IB,SCM,BBA,EN-BUS', 'Chuyên ngành Kinh doanh quốc tế & Đàm phán đa văn hóa'),
    -- === [BA] EC: Thương mại điện tử (8 môn) ===
    ('EAI201', 'AI in E-Commerce', 'AI trong thương mại điện tử', 3, true, 'BA', 'EC', 'EC', 'EC,DM,IS', 'Chuyên ngành Thương mại điện tử (E-Commerce)'),
    ('EDE201c', 'UI/UX Design for E-Commerce', 'Thiết kế trải nghiệm người dùng cho thương mại điện tử', 3, true, 'BA', 'EC', 'EC', 'EC,DM,IS', 'Chuyên ngành Thương mại điện tử (E-Commerce)'),
    ('EEC101', 'Introduction to E-Commerce', 'Nhập môn thương mại điện tử', 3, true, 'BA', 'EC', 'EC', 'EC,DM,IS', 'Chuyên ngành Thương mại điện tử (E-Commerce)'),
    ('ESM301', 'E-Commerce simulation', 'Mô phỏng thương mại điện tử', 3, true, 'BA', 'EC', 'EC', 'EC,DM,IS', 'Chuyên ngành Thương mại điện tử (E-Commerce)'),
    ('ISC301', 'e-Commerce', 'Thương mại điện tử', 3, true, 'BA', 'EC', 'EC', 'EC,DM,IS', 'Chuyên ngành Thương mại điện tử (E-Commerce)'),
    ('ISC302', 'E-Commerce', 'Thương mại điện tử', 3, true, 'BA', 'EC', 'EC', 'EC,DM,IS', 'Chuyên ngành Thương mại điện tử (E-Commerce)'),
    ('MKT309m', 'Omnichannel Marketing', 'Bán hàng đa kênh', 3, true, 'BA', 'EC', 'EC', 'EC,DM,IS', 'Chuyên ngành Thương mại điện tử (E-Commerce)'),
    ('PSE301', 'Payment Systems in E-Commerce', 'Hệ thống thanh toán trong thương mại điện tử', 3, true, 'BA', 'EC', 'EC', 'EC,DM,IS', 'Chuyên ngành Thương mại điện tử (E-Commerce)'),
    -- === [BA] BBA: Quản trị kinh doanh (56 môn) ===
    ('ACC101', 'Principles of Accounting', 'Nguyên lý kế toán', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('BBA_GRA_ELE', 'BBA Graduation Thesis Elective', 'Khóa luận tốt nghiệp Quản trị kinh doanh', 10, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Khóa luận tốt nghiệp Quản trị kinh doanh'),
    ('BDT201', 'Business Digital Transformation', 'Chuyển đổi số trong kinh doanh', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('BDT201c', 'Business Digital Transformation', 'Chuyển đổi số trong kinh doanh', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('BDT202c', 'Business Digital Transformation', 'Chuyển đổi số trong kinh doanh', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('BUE201', 'Business ethics', 'Đạo đức kinh doanh', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('ECO101', 'Business Environment', 'Môi trường kinh doanh', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('ECO102', 'Business Environment', 'Môi trường kinh doanh', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('ECO111', 'Microeconomics', 'Kinh tế vi mô', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('ECO121', 'Macroeconomics', 'Kinh tế vĩ mô', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('ETR401', 'Entrepreneurship', 'Khởi sự doanh nghiệp', 3, true, 'BA', 'BBA', 'BBA', 'ALL,BBA', 'Đại cương & Khởi nghiệp (Entrepreneurship)'),
    ('EXE_ELE', 'Entrepreneurship Group 1', 'Nhóm học phần Khởi nghiệp 1', 3, true, 'BA', 'BBA', 'BBA', 'ALL,BBA', 'Đại cương & Khởi nghiệp (Entrepreneurship)'),
    ('EXE101', 'Experiential Entrepreneurship 1', 'Trải nghiệm khởi nghiệp 1', 3, true, 'BA', 'BBA', 'BBA', 'ALL,BBA', 'Đại cương & Khởi nghiệp (Entrepreneurship)'),
    ('EXE201', 'Experiential Entrepreneurship 2', 'Trải nghiệm khởi nghiệp 2', 3, true, 'BA', 'BBA', 'BBA', 'ALL,BBA', 'Đại cương & Khởi nghiệp (Entrepreneurship)'),
    ('EXE401', 'Graduation Thesis Startup Project', 'Dự án khởi nghiệp tốt nghiệp', 10, true, 'BA', 'BBA', 'BBA', 'ALL,BBA', 'Đồ án tốt nghiệp Khởi nghiệp (Startup Capstone)'),
    ('EXE402', 'Graduation Thesis On A Startup Project', 'Dự án khởi nghiệp tốt nghiệp', 10, true, 'BA', 'BBA', 'BBA', 'ALL,BBA', 'Đồ án tốt nghiệp Khởi nghiệp (Startup Capstone)'),
    ('GPM201c', 'Professional Project Management', 'Quản trị dự án', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('GRA491', 'Graduation Thesis', 'Khóa luận tốt nghiệp', 5, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Khóa luận tốt nghiệp Quản trị kinh doanh'),
    ('GRA499', 'Graduation Thesis', 'Graduation Thesis', 10, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Khóa luận tốt nghiệp Quản trị kinh doanh'),
    ('GRC490', 'Interdisciplinary Business - Software Engineering Graduation Thesis', 'Khóa luận tốt nghiệp liên ngành Quản trị kinh doanh - Kỹ thuật phần mềm', 10, true, 'BA', 'BBA', 'BBA', 'BBA,SE,IS', 'Khóa luận tốt nghiệp liên ngành Quản trị kinh doanh - Kỹ thuật phần mềm'),
    ('GRP490', 'Graduation Thesis (Business Plan)', 'Khóa luận tốt nghiệp (theo hướng kế hoạch kinh doanh)', 10, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Khóa luận tốt nghiệp Quản trị kinh doanh'),
    ('HRM201c', 'Human Resource Management', 'Quản trị nhân sự', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('HRM202c', 'Human Resource Management', 'Quản trị nhân sự', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('LAW101', 'Business Law Fundamentals', 'Pháp luật kinh doanh', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,FIN,CF,SF,BF,EL', 'Cơ sở khối Kinh tế - Pháp luật kinh doanh'),
    ('LAW102', 'Business Law and Ethics Fundamentals', 'Luật và đạo đức kinh doanh', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,FIN,CF,SF,BF,EL', 'Cơ sở khối Kinh tế - Pháp luật kinh doanh'),
    ('LDS301', 'Leadership', 'Lãnh đạo', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('LQM301c', 'Lean and Quality Management', 'Quản trị chất lượng và tinh gọn', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('MAC102', 'Advanced Mathematics for Business', 'Toán cao cấp cho Kinh doanh', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('MAS202', 'Applied Statistics for business', 'Thống kê ứng dụng trong kinh doanh', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('MGT101', 'INTRODUCTION TO MANAGEMENT', 'INTRODUCTION TO MANAGEMENT', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('MGT102', 'Introduction to Management', 'Nguyên lý quản trị', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('MGT103', 'Introduction to Management', 'Nhập môn quản lý', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('MKG101', 'Management and Marketing Principles', 'Nguyên lý Quản trị và Marketing', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('MKT101', 'Marketing Principles', 'Nguyên lý Marketing', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('MKT102', 'Management and Marketing', 'Nhập trị Quản trị và Marketing', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('MMK101', 'Management and Marketing', 'Nhập môn Quản trị và Marketing', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('OBE101', 'Organizational behavior', 'Hành vi tổ chức', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('OBE102', 'Organizational Behavior', 'Hành vi tổ chức', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('OBE102c', 'Organizational Behavior', 'Hành vi tổ chức', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('OPM301', 'Operations Management', 'Quản trị vận hành', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('REM301', 'Research Methods', 'Phương pháp nghiên cứu', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('RMB301', 'Business Research Methods', 'Phương pháp nghiên cứu', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('RMB302', 'Research Methods & Quantitative Analysis', 'Phương pháp nghiên cứu và phân tích định lượng', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('SSB201', 'Advanced Business Communication', 'Kỹ năng giao tiếp nâng cao trong kinh doanh', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('SSC101', 'Business Communication', 'Kỹ năng giao tiếp', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('SSC102', 'Business Communication', 'Kỹ năng giao tiếp', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('SSC201', 'Effective presentation skills', 'Kỹ năng thuyết trình nâng cao', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('SSC302', 'Advanced Presentation Skills', 'Kỹ năng thuyết trình hiệu quả', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('SSC302c', 'Advanced Presentation Skills', 'Kỹ năng thuyết trình nâng cao', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('SSC302m', 'Public Speaking', 'Nói trước công chúng', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('SSM201', 'Management skills', 'Kỹ năng quản lý', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('STM301', 'Strategic Management', 'Quản trị chiến lược', 3, true, 'BA', 'BBA', 'BBA', 'BBA,DM,IB,EC,HM,TM,SCM,BA-DA,FIN,CF,SF,BF,EEM,CXM,PM', 'Cơ sở khối Kinh tế & Chuyên ngành Quản trị kinh doanh'),
    ('SYB301', 'Start Your Business', 'Khởi sự doanh nghiệp', 3, true, 'BA', 'BBA', 'BBA', 'ALL,BBA', 'Đại cương & Khởi nghiệp (Entrepreneurship)'),
    ('SYB302c', 'Entrepreneurship', 'Khởi sự doanh nghiệp', 3, true, 'BA', 'BBA', 'BBA', 'ALL,BBA', 'Đại cương & Khởi nghiệp (Entrepreneurship)'),
    ('SYB303', 'Startup Entrepreneurship', 'Khởi sự doanh nghiệp', 3, true, 'BA', 'BBA', 'BBA', 'ALL,BBA', 'Đại cương & Khởi nghiệp (Entrepreneurship)'),
    ('SYB303c', 'Start Your Business', 'Khởi sự doanh nghiệp', 3, true, 'BA', 'BBA', 'BBA', 'ALL,BBA', 'Đại cương & Khởi nghiệp (Entrepreneurship)'),
    -- === [BA] HM: Quản trị khách sạn (28 môn) ===
    ('ACH301', 'Accomodation management', 'Thực hành quản lý lưu trú', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('CIH201', 'Contemporary issues in hotel and tourism management', 'Các vấn đề đương đại ngành khách sạn, du lịch', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('FBM201', 'Food and Beverage Operations Management', 'Quản trị dịch vụ ăn uống', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('FBO201', 'Food and beverage service operations', 'Kỹ năng vận hành dịch vụ ẩm thực', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('FOM201', 'Front Office Operations and Management', 'Quản trị và vận hành sảnh', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('GRH491', 'Graduation Thesis - Hotel management', 'Khóa luận tốt nghiệp QTKS', 10, true, 'BA', 'HM', 'HM', 'HM,TM', 'Khóa luận tốt nghiệp Quản trị khách sạn'),
    ('HM_ELE', 'Graduation Elective', 'Hotel Management', 10, true, 'BA', 'HM', 'HM', 'HM,TM', 'Khóa luận tốt nghiệp Quản trị khách sạn'),
    ('HM_GRA_ELE', 'Hotel Management', 'Graduation Elective', 10, true, 'BA', 'HM', 'HM', 'HM,TM', 'Khóa luận tốt nghiệp Quản trị khách sạn'),
    ('HMO101', 'Introduction to Hospitality Management', 'Tổng quan Ngành Khách sạn dịch vụ quốc tế', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('HMO102', 'Introduction to Tourism & Hospitality industry', 'Tổng quan ngành Du lịch & Khách sạn', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('HOM201', 'Housekeeping Operations and Management', 'Quản lý và vận hành buồng phòng', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('HOM202', 'Hotel Operations Management', 'Quản trị vận hành khách sạn', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('HOM301', 'Hotel Revenue Management', 'Quản trị doanh thu khách sạn', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('HOM301c', 'Hotel Revenue Management', 'Quản trị doanh thu khách sạn', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('HOM302', 'Service Operation Management', 'Quản trị vận hành dịch vụ', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('LOD211', 'Front Office Management', 'Quản lý tiền sảnh, lễ tân', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('LOD212', 'Housekeeping management', 'Quản lý buồng phòng', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('LOD213', 'Housekeeping Operations', 'Nghiệp vụ buồng phòng', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('LOD214', 'Housekeeping management', 'Quản lý buồng phòng', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('LOD221', 'Front office operations and management 2', 'Quản lý tiền sảnh 2', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('LOD222', 'Front desk and receptionist skills', 'Nghiệp vụ tiền sảnh, lễ tân', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('RES201', 'Food Preparation and Science', 'Khoa học và chế biến thực phẩm', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('RES212', 'Wine, Beer, Spirits 1', 'Nghiệp vụ pha chế đồ uống 1', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('RES213', 'Wines, Beers, Spirits 1_', 'Nghiệp vụ pha chế đồ uống 1', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('RES214', 'Bar management', 'Quản trị bar', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('RES222', 'Wines, Beers, Spirits 2', 'Nghiệp vụ pha chế đồ uống 2', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('RES223', 'Bar Operations', 'Nghiệp vụ Bar', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    ('RES301', 'Food and Beverage Cost Control', 'Quản trị chi phí trong nhà hàng & dịch vụ ăn uống', 3, true, 'BA', 'HM', 'HM', 'HM,TM,CXM', 'Chuyên ngành Quản trị khách sạn & Dịch vụ nhà hàng'),
    -- === [BA] TM: Quản trị dịch vụ du lịch và lữ hành (18 môn) ===
    ('GRT491', 'Graduation Thesis - Travel and Tourism Management', 'Khóa luận tốt nghiệp QTDL&LH', 10, true, 'BA', 'TM', 'TM', 'TM,HM', 'Khóa luận tốt nghiệp Quản trị dịch vụ du lịch và lữ hành'),
    ('TAB201', 'Travel Agency Business', 'Kinh doanh đại lý du lịch', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('TM_ELE', 'Graduation Elective', 'Tourism and Travel Management', 10, true, 'BA', 'TM', 'TM', 'TM,HM', 'Khóa luận tốt nghiệp Quản trị dịch vụ du lịch và lữ hành'),
    ('TM_GRA_ELE', 'Graduation Elective - Tourism and Travel Management', 'Graduation Elective - Tourism and Travel Management', 10, true, 'BA', 'TM', 'TM', 'TM,HM', 'Khóa luận tốt nghiệp Quản trị dịch vụ du lịch và lữ hành'),
    ('TOC201', 'Cultural Tourism', 'Văn hoá du lịch', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('TTD202', 'Tourism destinations and routes of Vietnam', 'Tuyến điểm du lịch Việt Nam', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('TTD301', 'Tour Design and Development', 'Phát triển sản phẩm du lịch', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('TTG201', 'Tourism Geography', 'Địa lý du lịch', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('TTG311', 'Tourist guiding 1', 'Nghiệp vụ hướng dẫn du lịch 1', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('TTG321', 'Tourist guiding 2', 'Nghiệp vụ hướng dẫn du lịch 2', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('TTM201', 'Tourism and Travel Management', 'Quản trị du lịch và lữ hành', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('TTM202', 'Destination Management and Marketing_', 'Quản trị điểm đến và Marketing', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('TTM203', 'Consumer behavior in Tourism', 'Hành vi khách du lịch', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('TTO301', 'Tour Operations Management', 'Quản trị điều hành tour', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('TTS302', 'Sustainable Tourism', 'Du lịch bền vững', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('VNC101', 'Cơ sở Văn hoá Việt Nam', 'Cơ sở Văn hoá Việt Nam', 2, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('VNC103', 'Vietnamese Culture', 'Cơ sở Văn hoá Việt Nam', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    ('VNC104', 'Vietnamese Culture', 'Cơ sở văn hóa Việt Nam', 3, true, 'BA', 'TM', 'TM', 'TM,HM,MMC,GD', 'Chuyên ngành Quản trị dịch vụ du lịch và lữ hành & Văn hóa'),
    -- === [BA] SCM: Logistics và Quản lý chuỗi cung ứng toàn cầu (16 môn) ===
    ('GL_GRA_ELE', 'Graduation Elective - GL', 'Graduation Elective - GL', 10, true, 'BA', 'SCM', 'SCM', 'SCM,IB,PM', 'Khóa luận tốt nghiệp Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('GLA301', 'Air Transport', 'Vận tải hàng hóa bằng đường hàng không', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('GLC301', 'E-Customs', 'Khai báo hải quan điện tử', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('GLE201', 'Logistics and E-commerce', 'Logistics và thương mại điện tử', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('GLH301', 'Goods and Insurance', 'Hàng hóa và bảo hiểm', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('GLI201', 'International Logistics', 'Logistics quốc tế', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('GLO301', 'Operations Management', 'Quản trị vận hành', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('GLS301c', 'Global Supply chain Management Strategy', 'Chiến lược quản lý chuỗi cung ứng toàn cầu', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('GLT301', 'Business Logistics and Transportation', 'Logistics kinh doanh và vận tải', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('GSF301', 'Sea Transport and Forwarding', 'Vận tải, giao nhận hàng hóa bằng đường biển', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('LOG311', 'Customs Operations', 'Nghiệp vụ Hải quan', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('LOG321', 'Logistics and Transportation Management', 'Quản trị Logistics và vận tải', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('SCA301c', 'Supply Chain Analytics', 'Phân tích chuỗi cung ứng', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('SCM201', 'Supply Chain Management', 'Quản trị chuỗi cung ứng', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('SCM202', 'Introduction to Logistics and Supply Chain Management', 'Nhập môn Quản lý Logistics và chuỗi cung ứng', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    ('SCM303', 'Logistics and Supply Chain Management', 'Logistics và quản lý chuỗi cung ứng', 3, true, 'BA', 'SCM', 'SCM', 'SCM,PM,IB,EC', 'Chuyên ngành Logistics và Quản lý chuỗi cung ứng toàn cầu'),
    -- === [BA] BA-DA: Phân tích kinh doanh (16 môn) ===
    ('AIB301c', 'AI for Business', 'Ứng dụng TTNT cho thương mại', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('BCP201', 'Business Computing', 'Công nghệ thông tin trong kinh doanh', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('BDA201', 'Business Data Analytics', 'Phân tích dữ liệu kinh doanh', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('BDM201', 'Business Decision Making', 'Ra quyết định trong kinh doanh', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('BPF201', 'Business Process Fundamentals', 'Nền tảng quy trình kinh doanh', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('BPS301', 'Business Process Management System', 'Hệ thống quản lý quy trình kinh doanh', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('DSS301', 'Decision Support System', 'Hệ thống hỗ trợ ra quyết định', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('DTA301', 'Data Analysis', 'Phân tích dữ liệu', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('EDA301', 'Data analysis', 'Phân tích dữ liệu', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('EDB201', 'Database Application', 'Ứng dụng cơ sở dữ liệu', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('FDA201c', 'Fundamentals of Data Analytics', 'Cơ sở phân tích dữ liệu', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('ITB301c', 'Business Intelligence (BI)', 'Kinh doanh thông minh', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('ITB302c', 'Business Intelligence (BI)', 'Kinh doanh thông minh', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('PRE201', 'Excel Programming', 'Lập trình Excel', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('PRE201c', 'Excel Skills for Business', 'Kỹ năng Excel ứng dụng trong kinh doanh', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    ('TBI301c', 'Technology for BI Analysts', 'Công nghệ cho nhà phân tích kinh doanh thông minh', 3, true, 'BA', 'BA-DA', 'BA-DA', 'BA-DA,IS,DS,BBA,FIN,SF', 'Chuyên ngành Phân tích kinh doanh (Business Analytics) & BI'),
    -- === [BA] FIN: Công nghệ tài chính (Fintech) (6 môn) ===
    ('BDF201', 'Blockchain and decentralized finance', 'Công nghệ Blockchain và Tài chính phi tập trung', 3, true, 'BA', 'FIN', 'FIN', 'FIN,SF,BF,CF', 'Chuyên ngành Công nghệ tài chính (Fintech) & Blockchain'),
    ('BFT201', 'Applications of Technology in Digital Banking and Finance', 'Ứng dụng công nghệ trong Ngân hàng số - tài chính', 3, true, 'BA', 'FIN', 'FIN', 'FIN,SF,BF,CF', 'Chuyên ngành Công nghệ tài chính (Fintech) & Blockchain'),
    ('DTF201c', 'Digital Transformation in Finance Services', 'Chuyển đổi số trong dịch vụ tài chính', 3, true, 'BA', 'FIN', 'FIN', 'FIN,SF,BF,CF', 'Chuyên ngành Công nghệ tài chính (Fintech) & Blockchain'),
    ('FTF301m', 'Foundation and Application of Financial Technology', 'Nền tảng và ứng dụng trong tài chính công nghệ', 3, true, 'BA', 'FIN', 'FIN', 'FIN,SF,BF,CF', 'Chuyên ngành Công nghệ tài chính (Fintech) & Blockchain'),
    ('FTM301', 'Fintech and Managerial Application', 'Tài chính công nghệ và ứng dụng trong quản trị', 3, true, 'BA', 'FIN', 'FIN', 'FIN,SF,BF,CF', 'Chuyên ngành Công nghệ tài chính (Fintech) & Blockchain'),
    ('FTP301', 'Payments, Crypto currencies and blockchain', 'Phương tiện thanh toán, tiền điện tử và công nghệ chuỗi khối', 3, true, 'BA', 'FIN', 'FIN', 'FIN,SF,BF,CF', 'Chuyên ngành Công nghệ tài chính (Fintech) & Blockchain'),
    -- === [BA] CF: Tài chính doanh nghiệp (15 môn) ===
    ('ACC302', 'Managerial Accounting', 'Kế toán quản trị', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('ACC305', 'Financial Statement Analysis', 'Phân tích báo cáo tài chính', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('BKG302', 'Investment Project Appraisal', 'Thẩm định dự án đầu tư', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('BKG303', 'Investment Project Appraisal', 'Thẩm định dự án đầu tư', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('FAC201', 'Financial Accouting', 'Kế toán tài chính', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('FIN_GRA_ELE', 'Graduation Elective - Finance', 'Graduation Elective - Finance', 10, true, 'BA', 'CF', 'CF', 'CF,FIN,SF,BF', 'Khóa luận tốt nghiệp Tài chính'),
    ('FIN202', 'Principles of Corporate Finance', 'Tài chính Doanh nghiệp', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('FIN303', 'Advanced Corporate Finance', 'Tài chính doanh nghiệp nâng cao', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('FIN306c', 'Financial Reporting', 'Báo cáo tài chính', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('FIN307', 'Financial Taxation', 'Thuế doanh nghiệp', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('FIN308', 'International Corporate Finance', 'Tài chính doanh nghiệp quốc tế', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('FIN402', 'Derivatives', 'Công cụ phái sinh', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('FIN403', 'Mergers and Acquisitions', 'Mua bán và Sáp nhập', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('FIN406', 'Financial Risk Management', 'Quản trị rủi ro tài chính', 3, true, 'BA', 'CF', 'CF', 'CF,BF,SF,FIN,BBA', 'Chuyên ngành Tài chính doanh nghiệp & Kế toán'),
    ('GRF491', 'Graduation Thesis - Finance', 'Khóa luận tốt nghiệp - Tài chính', 10, true, 'BA', 'CF', 'CF', 'CF,FIN,SF,BF', 'Khóa luận tốt nghiệp Tài chính'),
    -- === [BA] SF: Tài chính thông minh (9 môn) ===
    ('AID301m', 'AI for Trading', 'Ứng dụng TTNT cho giao dịch', 3, true, 'BA', 'SF', 'SF', 'SF,FIN,CF,BF,BA-DA', 'Chuyên ngành Tài chính thông minh (Smart Finance) & Phân tích đầu tư'),
    ('AIE301m', 'AI for Trading', 'Ứng dụng TTNT cho giao dịch', 3, true, 'BA', 'SF', 'SF', 'SF,FIN,CF,BF,BA-DA', 'Chuyên ngành Tài chính thông minh (Smart Finance) & Phân tích đầu tư'),
    ('ATA301', 'Applied Technical Analysis', 'Ứng dụng phân tích kỹ thuật', 3, true, 'BA', 'SF', 'SF', 'SF,FIN,CF,BF,BA-DA', 'Chuyên ngành Tài chính thông minh (Smart Finance) & Phân tích đầu tư'),
    ('FIM301', 'Valuation and financial modeling', 'Valuation and financial modeling', 3, true, 'BA', 'SF', 'SF', 'SF,FIN,CF,BF,BA-DA', 'Chuyên ngành Tài chính thông minh (Smart Finance) & Phân tích đầu tư'),
    ('FIM302c', 'Financial modelling', 'Mô hình tài chính', 3, true, 'BA', 'SF', 'SF', 'SF,FIN,CF,BF,BA-DA', 'Chuyên ngành Tài chính thông minh (Smart Finance) & Phân tích đầu tư'),
    ('FIN304', 'Behavioral finance', 'Tài chính hành vi', 3, true, 'BA', 'SF', 'SF', 'SF,FIN,CF,BF,BA-DA', 'Chuyên ngành Tài chính thông minh (Smart Finance) & Phân tích đầu tư'),
    ('FIN305', 'Technical analysis', 'Phân tích kỹ thuật', 3, true, 'BA', 'SF', 'SF', 'SF,FIN,CF,BF,BA-DA', 'Chuyên ngành Tài chính thông minh (Smart Finance) & Phân tích đầu tư'),
    ('FIN404m', 'Fixed Income Investment', 'Đầu tư thu nhập cố định', 3, true, 'BA', 'SF', 'SF', 'SF,FIN,CF,BF,BA-DA', 'Chuyên ngành Tài chính thông minh (Smart Finance) & Phân tích đầu tư'),
    ('FIN405c', 'Investment Portfolio', 'Quản lý danh mục đầu tư', 3, true, 'BA', 'SF', 'SF', 'SF,FIN,CF,BF,BA-DA', 'Chuyên ngành Tài chính thông minh (Smart Finance) & Phân tích đầu tư'),
    -- === [BA] BF: Tài chính ngân hàng (7 môn) ===
    ('BF_GRA_ELE', 'Digital Banking - Finance Graduation Thesis Elective', 'Ngân hàng số - Luận văn tốt nghiệp chuyên ngành Tài chính', 10, true, 'BA', 'BF', 'BF', 'BF,FIN,CF,SF', 'Khóa luận tốt nghiệp Tài chính - Ngân hàng số'),
    ('BFC301', 'Credit analysis and loan management', 'Quản lý tín dụng và khoản vay', 3, true, 'BA', 'BF', 'BF', 'BF,FIN,CF,SF', 'Chuyên ngành Tài chính ngân hàng & Ngân hàng số'),
    ('BFD301', 'Digital Banking', 'Ngân hàng số', 3, true, 'BA', 'BF', 'BF', 'BF,FIN,CF,SF', 'Chuyên ngành Tài chính ngân hàng & Ngân hàng số'),
    ('BMD201', 'Banking Management in the Digital Age', 'Quản trị ngân hàng trong kỷ nguyên số', 3, true, 'BA', 'BF', 'BF', 'BF,FIN,CF,SF', 'Chuyên ngành Tài chính ngân hàng & Ngân hàng số'),
    ('CBM201', 'Central Bank and Monetary Policies', 'Ngân hàng Trung ương và các chính sách tiền tệ', 3, true, 'BA', 'BF', 'BF', 'BF,FIN,CF,SF', 'Chuyên ngành Tài chính ngân hàng & Ngân hàng số'),
    ('FIN201', 'Kinh tế tiền tệ và kinh tế toàn cầu', 'Monetary Economics and Global Economy', 3, true, 'BA', 'BF', 'BF', 'BF,FIN,CF,SF', 'Chuyên ngành Tài chính ngân hàng & Ngân hàng số'),
    ('FIN301', 'Financial Markets and Institutions', 'Thị trường tài chính và các định chế tài chính', 3, true, 'BA', 'BF', 'BF', 'BF,FIN,CF,SF', 'Chuyên ngành Tài chính ngân hàng & Ngân hàng số'),
    -- === [BA] EEM: Quản trị giải trí và sự kiện (7 môn) ===
    ('EVN201', 'Event Planning', 'Tổ chức sự kiện', 3, true, 'BA', 'EEM', 'EEM', 'EEM,PR,HM,TM', 'Chuyên ngành Quản trị giải trí và sự kiện'),
    ('EVN202', 'Conventions and Tradeshows', 'Hội nghị và Hội chợ thương mại', 3, true, 'BA', 'EEM', 'EEM', 'EEM,PR,HM,TM', 'Chuyên ngành Quản trị giải trí và sự kiện'),
    ('EVN203', 'Special Events and Wedding Production', 'Sự kiện đặc biêt và tổ chức tiệc cưới', 3, true, 'BA', 'EEM', 'EEM', 'EEM,PR,HM,TM', 'Chuyên ngành Quản trị giải trí và sự kiện'),
    ('EVN204', 'Event management and operation', 'Vận hành và giám sát tổ chức sự kiện', 3, true, 'BA', 'EEM', 'EEM', 'EEM,PR,HM,TM', 'Chuyên ngành Quản trị giải trí và sự kiện'),
    ('EVN205', 'Event Management For PR', 'Quản trị sự kiện trong quan hệ công chúng', 3, true, 'BA', 'EEM', 'EEM', 'EEM,PR,HM,TM', 'Chuyên ngành Quản trị giải trí và sự kiện'),
    ('EVN301', 'Event Management', 'Quản trị sự kiện', 3, true, 'BA', 'EEM', 'EEM', 'EEM,PR,HM,TM', 'Chuyên ngành Quản trị giải trí và sự kiện'),
    ('EVP201', 'Event Planning', 'Tổ chức sự kiện', 3, true, 'BA', 'EEM', 'EEM', 'EEM,PR,HM,TM', 'Chuyên ngành Quản trị giải trí và sự kiện'),
    -- === [BA] CXM: Quản trị trải nghiệm khách hàng (3 môn) ===
    ('EDC301', 'Digital Customer Insight and Analytics', 'Trải nghiệm khách hàng số và phân tích', 3, true, 'BA', 'CXM', 'CXM', 'CXM,DM,HM,BBA,EC', 'Chuyên ngành Quản trị trải nghiệm khách hàng & Marketing dịch vụ'),
    ('GEM201', 'Managing Guest Experience', 'Quản trị trải nghiệm khách hàng', 3, true, 'BA', 'CXM', 'CXM', 'CXM,DM,HM,BBA,EC', 'Chuyên ngành Quản trị trải nghiệm khách hàng & Marketing dịch vụ'),
    ('MKT202', 'Service Marketing Management', 'Quản trị Marketing dịch vụ', 3, true, 'BA', 'CXM', 'CXM', 'CXM,DM,HM,BBA,EC', 'Chuyên ngành Quản trị trải nghiệm khách hàng & Marketing dịch vụ'),
    -- === [BA] PM: Quản trị thu mua (3 môn) ===
    ('SCM301m', 'Procurement and Global Sourcing', 'Mua sắm và tìm nguồn cung ứng toàn cầu', 3, true, 'BA', 'PM', 'PM', 'PM,SCM,IB', 'Chuyên ngành Quản trị thu mua (Procurement & Global Sourcing)'),
    ('SCM302', 'Procurement and Global Sourcing', 'Thu mua toàn cầu', 3, true, 'BA', 'PM', 'PM', 'PM,SCM,IB', 'Chuyên ngành Quản trị thu mua (Procurement & Global Sourcing)'),
    ('SCM302m', 'Procurement and Global Sourcing', 'Thu mua toàn cầu', 3, true, 'BA', 'PM', 'PM', 'PM,SCM,IB', 'Chuyên ngành Quản trị thu mua (Procurement & Global Sourcing)'),
    -- === [MC] MMC: Truyền thông đa phương tiện (43 môn) ===
    ('ABA201c', 'AI and Big Data Analytics for Communications', 'Trí tuệ nhân tạo và phân tích dữ liệu lớn trong truyền thông', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('ADP201', 'Audio Production', 'Sản xuất Audio', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('AMI301c', 'AI in communication', 'Ứng dụng AI trong truyền thông', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('AVP201', 'Audio-Visual Practice', 'Thực hành nghe-nhìn', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('BBA_MC_GRA_ELE', 'Graduation Elective for BBA_MC', 'Học phần lựa chọn tốt nghiệp chuyên ngành Quản trị truyền thông đa phương tiện', 10, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Đồ án tốt nghiệp Truyền thông đa phương tiện'),
    ('BCT_ELE', 'Elective', 'Học phần lựa chọn', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Học phần tự chọn khối Công nghệ truyền thông'),
    ('BCT_MC_GMC', 'Capstone Project Multimedia Communications', 'Đồ án tốt nghiệp_Truyền thông đa phương tiện', 10, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Đồ án tốt nghiệp Truyền thông đa phương tiện'),
    ('CMC201', 'Creative Writing', 'Sản xuất nội dung sáng tạo', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('CMC201c', 'Creative Writing', 'Sản xuất nội dung sáng tạo', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('CRM401', 'Phương pháp nghiên cứu', 'Research Method', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('DPS201c', 'Dynamic Public Speaking', 'Nghệ thuật Diễn thuyết trước công chúng', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('ECW301c', 'Effective Communication: Writing, Design, and Presentation', 'Kỹ năng truyền thông: viết, thiết kế và trình bày', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('FMM101', 'Fundamentals of Multimedia', 'Nhập môn truyền thông đa phương tiện', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('GRA497', 'Capstone Project Multimedia Communications', 'Đồ án tốt nghiệp Truyền thông đa phương tiện', 10, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Đồ án tốt nghiệp Truyền thông đa phương tiện'),
    ('ISM201', 'Introduction to strategic communication', 'Giới thiệu về truyền thông chiến lược', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('LAE101', 'Law and Ethics in Media and Communication', 'Luật pháp và đạo đức trong lĩnh vực truyền thông', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('LAE102', 'Law and Ethics in Media and Communication', 'Luật pháp và đạo đức trong lĩnh vực truyền thông', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MC_GRA_ELE', 'Capstone Project Multimedia Communications', 'Đồ án tốt nghiệp_Truyền thông đa phương tiện', 10, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Đồ án tốt nghiệp Truyền thông đa phương tiện'),
    ('MCO201', 'Transmedia Storytelling', 'Thuật kể chuyện đa phương tiện', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MCO201c', 'Transmedia Storytelling', 'Thuật kể chuyện đa phương tiện', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MCO201m', 'Transmedia Storytelling', 'Thuật kể chuyện đa phương tiện', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MCO206', 'Intercultural Communication', 'Truyền thông liên văn hóa', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MCO301', 'Research methods in Communication', 'Research methods in Communication', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MCO302', 'Intercultural Communication', 'Truyền thông liên văn hóa', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MED201', 'New Media Technology', 'Các loại hình Truyền thông đương đại', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MED201c', 'New Media Technology', 'Các loại hình Truyền thông đương đại', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MEP201', 'Multimedia Production Project', 'Dự án sản xuất sản phẩm TTĐPT', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MEP301', 'Multimedia Production Project', 'Dự án sản xuất sản phẩm TTĐPT', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MIT101c', 'Media Innovation and Trends', 'Đổi mới và Xu hướng truyền thông', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MIT201c', 'Media Innovation and Trends', 'Đổi mới và Xu hướng truyền thông', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MMP101', 'Media Psychology', 'Tâm lý học truyền thông', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MMP201', 'MEDIA PSYCHOLOGY', 'Tâm lý học truyền thông', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('MPR201', 'Media production: Theory and practice', 'Sản xuất Truyền thông: Lý thuyết và Thực hành', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('PSP301', 'Public speaking and presentation', 'Nói trước công chúng', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('RMC201', 'Research methods in Communication', 'Phương pháp nghiên cứu truyền thông', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('RMC301', 'Research methods in Communication', 'Phương pháp nghiên cứu trong truyền thông', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('RMC301m', 'Research methods in Communication', 'Phương pháp nghiên cứu trong truyền thông', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('SDP201', 'Sound Production', 'Sản xuất âm thanh', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('VDE301', 'Digital Video Editing', 'Dựng phim kỹ thuật số', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('VDP201', 'Video Production', 'Sản xuất video', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('VDP301', 'Video Production', 'Sản xuất Video', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('WDA201', 'Writing in the Digital age', 'Kỹ năng Viết trong kỷ nguyên số', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    ('WMC201', 'Media Writing', 'Viết cho truyền thông đa phương tiện', 3, true, 'MC', 'MMC', 'MMC', 'MMC,PR,IMC,BC', 'Cơ sở & Chuyên ngành Truyền thông đa phương tiện'),
    -- === [MC] PR: Quan hệ công chúng (15 môn) ===
    ('BCT_PR_GPR', 'Capstone Project Public Relations', 'Đồ án tốt nghiệp Quan hệ công chúng', 10, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC', 'Đồ án tốt nghiệp Quan hệ công chúng (PR)'),
    ('CCM201', 'Crisis Communications Management', 'Quản trị khủng hoảng truyền thông', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    ('CCM301', 'Crisis Communications Management', 'Quản trị truyền thông khủng hoảng', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    ('CCO201', 'Corporate Communication', 'Truyền thông doanh nghiệp', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    ('CEM201', 'Celebrities Management', 'Quản lý người nổi tiếng', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    ('CRM301', 'Crisis Communication & Reputation Management', 'Quản trị truyền thông khủng hoảng và danh tiếng', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    ('EPR301', 'Entertainment Public Relation', 'Quan hệ công chúng ngành Giải trí', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    ('PFE201', 'Public Relations Management for events', 'PR cho sự kiện', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    ('PR_GRA_ELE', 'Capstone Project Public Relations', 'Đồ án tốt nghiệp Quan hệ công chúng', 10, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC', 'Đồ án tốt nghiệp Quan hệ công chúng (PR)'),
    ('PRE202', 'Public Relations principles and strategies', 'Chiến lược quan hệ công chúng', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    ('PRE203', 'Introduction to Public Relations', 'Giới thiệu về quan hệ công chúng', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    ('PRE301', 'Public Relations principles and strategies', 'Chiến lược quan hệ công chúng', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    ('PRW301', 'Professional Public Relations Writing', 'Viết bài PR chuyên nghiệp', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    ('RMA301', 'Reputation Management', 'Quản trị danh tiếng doanh nghiệp', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    ('SCI301', 'Media and Celebrities, Influencers', 'Truyền thông và người nổi tiếng, người có ảnh hưởng Media and Celebrities, Influencers', 3, true, 'MC', 'PR', 'PR', 'PR,MMC,IMC,BC,EEM', 'Chuyên ngành Quan hệ công chúng (PR) & Quản trị danh tiếng'),
    -- === [MC] IMC: Truyền thông Marketing tích hợp (11 môn) ===
    ('CAA201', 'Communications and advertising', 'Nguyên lý truyền thông và quảng cáo', 3, true, 'MC', 'IMC', 'IMC', 'IMC,BC,MMC,PR,DM', 'Chuyên ngành Truyền thông Marketing tích hợp (IMC)'),
    ('CAM201', 'Creating Advertising in Digital & Immersive Media', 'Sáng tạo quảng cáo trong truyền thông số và nhập vai', 3, true, 'MC', 'IMC', 'IMC', 'IMC,BC,MMC,PR,DM', 'Chuyên ngành Truyền thông Marketing tích hợp (IMC)'),
    ('CSP201', 'Content Strategy and Planning', 'Chiến lược và Hoạch định Nội dung', 3, true, 'MC', 'IMC', 'IMC', 'IMC,BC,MMC,PR,DM', 'Chuyên ngành Truyền thông Marketing tích hợp (IMC)'),
    ('CSP201m', 'Content Strategy for Professionals', 'Xây dựng chiến lược nội dung', 3, true, 'MC', 'IMC', 'IMC', 'IMC,BC,MMC,PR,DM', 'Chuyên ngành Truyền thông Marketing tích hợp (IMC)'),
    ('CSP202m', 'Introduction of Content Strategy', 'Nhập môn chiến lược nội dung', 3, true, 'MC', 'IMC', 'IMC', 'IMC,BC,MMC,PR,DM', 'Chuyên ngành Truyền thông Marketing tích hợp (IMC)'),
    ('IMC301', 'Intergrated Marketing Communication in Digital World', 'Chiến lược truyền thông marketing tích hợp', 3, true, 'MC', 'IMC', 'IMC', 'IMC,BC,MMC,PR,DM', 'Chuyên ngành Truyền thông Marketing tích hợp (IMC)'),
    ('IMC301c', 'Intergrated Marketing Communication in Digital World', 'Chiến lược truyền thông marketing tích hợp', 3, true, 'MC', 'IMC', 'IMC', 'IMC,BC,MMC,PR,DM', 'Chuyên ngành Truyền thông Marketing tích hợp (IMC)'),
    ('MKT304', 'Integrated Marketing Communications', 'Truyền thông Marketing tích hợp', 3, true, 'MC', 'IMC', 'IMC', 'IMC,BC,MMC,PR,DM', 'Chuyên ngành Truyền thông Marketing tích hợp (IMC)'),
    ('MKT304c', 'Integrated Marketing Communication', 'Truyền thông Marketing tích hợp', 3, true, 'MC', 'IMC', 'IMC', 'IMC,BC,MMC,PR,DM', 'Chuyên ngành Truyền thông Marketing tích hợp (IMC)'),
    ('MPL201', 'Media Planning', 'Lập kế hoạch truyền thông', 3, true, 'MC', 'IMC', 'IMC', 'IMC,BC,MMC,PR,DM', 'Chuyên ngành Truyền thông Marketing tích hợp (IMC)'),
    ('VMC201c', 'Viral Marketing Communication', 'Truyền thông Marketing lan truyền', 3, true, 'MC', 'IMC', 'IMC', 'IMC,BC,MMC,PR,DM', 'Chuyên ngành Truyền thông Marketing tích hợp (IMC)'),
    -- === [MC] BC: Truyền thông thương hiệu (6 môn) ===
    ('AMM301', 'Account management', 'Quản trị quan hệ đối tác chiến lược', 3, true, 'MC', 'BC', 'BC', 'BC,IMC,MMC,PR,DM', 'Chuyên ngành Truyền thông thương hiệu (Brand Communication)'),
    ('BCJ201c', 'Branding: The Creative Journey', 'Nghệ thuật xây dựng câu chuyện thương hiệu', 3, true, 'MC', 'BC', 'BC', 'BC,IMC,MMC,PR,DM', 'Chuyên ngành Truyền thông thương hiệu (Brand Communication)'),
    ('BRA201', 'Introduction to Brand Management', 'Giới thiệu về quản trị thương hiệu', 3, true, 'MC', 'BC', 'BC', 'BC,IMC,MMC,PR,DM', 'Chuyên ngành Truyền thông thương hiệu (Brand Communication)'),
    ('BRA301', 'Brand Management', 'Quản trị thương hiệu', 3, true, 'MC', 'BC', 'BC', 'BC,IMC,MMC,PR,DM', 'Chuyên ngành Truyền thông thương hiệu (Brand Communication)'),
    ('PIA201c', 'Art of Pitching', 'Nghệ thuật thương thuyết', 3, true, 'MC', 'BC', 'BC', 'BC,IMC,MMC,PR,DM', 'Chuyên ngành Truyền thông thương hiệu (Brand Communication)'),
    ('SSP201', 'Pitching creative ideas', 'Nghệ thuật thuyết phục và bán ý tưởng', 3, true, 'MC', 'BC', 'BC', 'BC,IMC,MMC,PR,DM', 'Chuyên ngành Truyền thông thương hiệu (Brand Communication)'),
    -- === [LAW] EL: Luật kinh tế (27 môn) ===
    ('APL201', 'Administrative Law and Administrative Procedure Law', 'Luật Hành chính và Luật Tố tụng hành chính', 4, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('BCL301', 'Banking and Credit Institutions Law', 'Luật ngân hàng and các tổ chức tín dụng', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL,BBA,BF,CF', 'Chuyên ngành Luật kinh tế, Tài chính & Doanh nghiệp'),
    ('BFL301', 'Law of Banking & Finance', 'Luật Tài chính - Ngân hàng', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL,BBA,BF,CF', 'Chuyên ngành Luật kinh tế, Tài chính & Doanh nghiệp'),
    ('BLA_GRA', 'Law Graduation Thesis Electives', 'Khóa luận tốt nghiệp ngành Luật', 10, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Khóa luận tốt nghiệp ngành Luật'),
    ('CIL201', 'Civil Law', 'Luật Dân sự', 4, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('CIL211', 'Civil Law 1', 'Luật Dân sự 1', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('CML201', 'Commercial Law', 'Luật thương mại', 2, true, 'LAW', 'EL', 'EL', 'EL,ITL,BBA,BF,CF', 'Chuyên ngành Luật kinh tế, Tài chính & Doanh nghiệp'),
    ('COL201', 'Constitutional Law', 'Luật Hiến pháp', 2, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('COR201', 'Corporate Law', 'Luật doanh nghiệp', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL,BBA,BF,CF', 'Chuyên ngành Luật kinh tế, Tài chính & Doanh nghiệp'),
    ('CPL301', 'Civil Procedure Law', 'Luật Tố tụng dân sự', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('CRL201', 'Criminal Law (General Part)', 'Luật Hình sự (Phần chung)', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('CRL301', 'Criminal Law (Special Part)', 'Luật hình sự (phần tội phạm)', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('CRP301', 'Criminal Procedure Law', 'Luật Tố tụng hình sự', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('FTL201', 'Financial and Tax Law', 'Luật tài chính và thuế', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL,BBA,BF,CF', 'Chuyên ngành Luật kinh tế, Tài chính & Doanh nghiệp'),
    ('HSL101', 'History of State and Law', 'Lịch sử nhà nước và pháp luật', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('IBL301', 'Insurance Business Law', 'Luật kinh doanh bảo hiểm', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL,BBA,BF,CF', 'Chuyên ngành Luật kinh tế, Tài chính & Doanh nghiệp'),
    ('IVL301', 'Investment Law', 'Luật đầu tư', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL,BBA,BF,CF', 'Chuyên ngành Luật kinh tế, Tài chính & Doanh nghiệp'),
    ('LAL201', 'Land Law', 'Luật Đất đai', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL,BBA,BF,CF', 'Chuyên ngành Luật kinh tế, Tài chính & Doanh nghiệp'),
    ('LBL201', 'Labour Law', 'Luật Lao động', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL,BBA,BF,CF', 'Chuyên ngành Luật kinh tế, Tài chính & Doanh nghiệp'),
    ('LCE201', 'Legal Career Orientation and Legal Ethics', 'Định hướng các nghề luật và Đạo đức nghề luật', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('LDC201', 'Legal Drafting and Contract Construction', 'Soạn thảo, xây dựng văn bản pháp lý và hợp đồng', 2, true, 'LAW', 'EL', 'EL', 'EL,ITL,BBA,BF,CF', 'Chuyên ngành Luật kinh tế, Tài chính & Doanh nghiệp'),
    ('LEI201', 'Law and Ethics in Business and Investment', 'Luật và đạo đức trong kinh doanh và đầu tư', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL,BBA,BF,CF', 'Chuyên ngành Luật kinh tế, Tài chính & Doanh nghiệp'),
    ('MFL201', 'Marriage and Family Law', 'Luật hôn nhân gia đình', 2, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('PLT101', 'Political - Legal Theories', 'Các học thuyết chính trị - pháp lý', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('RWS301', 'Legal Research Methods and Writing Skills', 'Phương pháp nghiên cứu và kỹ năng viết pháp lý', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    ('SEL301', 'Securities Law', 'Luật chứng khoán', 3, true, 'LAW', 'EL', 'EL', 'EL,ITL,BBA,BF,CF', 'Chuyên ngành Luật kinh tế, Tài chính & Doanh nghiệp'),
    ('TSL101', 'Theories of State and Law', 'Lý luận chung về nhà nước và pháp luật', 4, true, 'LAW', 'EL', 'EL', 'EL,ITL', 'Cơ sở ngành & Chuyên ngành Luật'),
    -- === [LAW] ITL: Luật thương mại quốc tế (7 môn) ===
    ('ACL201', 'The Law of ASEAN Community', 'Pháp luật cộng đồng ASEAN', 2, true, 'LAW', 'ITL', 'ITL', 'ITL,EL,IB', 'Chuyên ngành Luật thương mại quốc tế & Sở hữu trí tuệ'),
    ('IPL201', 'Intellectual Property Law', 'Luật sở hữu trí tuệ', 2, true, 'LAW', 'ITL', 'ITL', 'ITL,EL,IB', 'Chuyên ngành Luật thương mại quốc tế & Sở hữu trí tuệ'),
    ('IPR102', 'Intellectual Property Rights', 'Luật sở hữu trí tuệ', 3, true, 'LAW', 'ITL', 'ITL', 'ITL,EL,IB', 'Chuyên ngành Luật thương mại quốc tế & Sở hữu trí tuệ'),
    ('IPR121', 'Intellectual Property Rights', 'Luật sở hữu trí tuệ', 2, true, 'LAW', 'ITL', 'ITL', 'ITL,EL,IB', 'Chuyên ngành Luật thương mại quốc tế & Sở hữu trí tuệ'),
    ('ITL201', 'International Trade Law', 'Luật thương mại quốc tế', 2, true, 'LAW', 'ITL', 'ITL', 'ITL,EL,IB', 'Chuyên ngành Luật thương mại quốc tế & Sở hữu trí tuệ'),
    ('PIL201', 'Public International Law', 'Công pháp quốc tế', 3, true, 'LAW', 'ITL', 'ITL', 'ITL,EL,IB', 'Chuyên ngành Luật thương mại quốc tế & Sở hữu trí tuệ'),
    ('PRL201', 'Private International Law', 'Tư pháp quốc tế', 3, true, 'LAW', 'ITL', 'ITL', 'ITL,EL,IB', 'Chuyên ngành Luật thương mại quốc tế & Sở hữu trí tuệ'),
    -- === [EN] EN-GEN: Ngôn ngữ Anh (91 môn) ===
    ('BEN_ELE', 'Elective', 'Học phần lựa chọn', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Anh'),
    ('BEN_GRA_ELE', 'BEN Graduation Elective', 'Học phần tốt nghiệp lựa chọn ngành Ngôn ngữ Anh', 10, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Anh'),
    ('CTI401', 'Translation & Interpreting', 'Biên - Phiên dịch', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EAL201', 'Academic Listening', 'Nghe học thuật', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EAL202', 'Academic English Listening', 'Nghe tiếng Anh học thuật', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EAL202c', 'Academic English Listening', 'Nghe tiếng Anh học thuật', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EAW211', 'English Academic Writing 1', 'Viết học thuật tiếng Anh 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EAW212', 'Academic English Writing 1', 'Viết tiếng Anh học thuật 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EAW221', 'English Academic Writing 2', 'Viết học thuật tiếng Anh 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EAW222', 'Academic English Writing 2', 'Viết tiếng Anh học thuật 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EAW301', 'Academic English Writing', 'Viết tiếng Anh học thuật', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ECB101', 'Culture of English-Speaking Countries', 'Văn hóa các nước nói tiếng Anh', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ECR201', 'Critical Reading', 'Đọc hiểu', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ECR202', 'Critical Reading in English', 'Kỹ năng đọc tư duy phản biện tiếng Anh', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ECR301', 'Critical Reading in English', 'Kỹ năng đọc tư duy phản biện tiếng Anh', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ECR302', 'Critical Reading in English', 'Kỹ năng đọc tư duy phản biện tiếng Anh', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EDC401', 'English Discourse Analysis', 'EDC401', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EIP401', 'English Interpretation for Public Services', 'Phiên dịch tiếng Anh cho dịch vụ công', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EIT491', 'English for standardized tests', 'Tiếng Anh luyện thi chứng chỉ quốc tế', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EJR301', 'Communicative Confidence and Job Readiness Skills Course', 'Khóa học kỹ năng tự tin giao tiếp và sẵn sàng cho công việc', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELI301', 'Interpretation 1', 'Phiên dịch 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELI302', 'English Interpretation 1', 'Phiên dịch tiếng Anh 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELI401', 'Interpretation 2', 'Phiên dịch 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELI402', 'English Interpretation 2', 'Phiên dịch tiếng Anh 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELP311c', 'English Language Teaching part 1', 'Giảng dạy ngôn ngữ Anh phần 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELP321c', 'English Language Teaching part 2', 'Giảng dạy ngôn ngữ Anh phần 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELP491', 'Graduation Project – English Studies', 'Đồ án tốt nghiệp', 10, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Anh'),
    ('ELR301', 'Research Methods', 'Phương pháp nghiên cứu', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELS401c', 'Academic Listening and Speaking', 'Nghe Nói học thuật', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELT301', 'Translation 1', 'Biên dịch 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELT302', 'English Translation 1', 'Biên dịch tiếng Anh 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELT401', 'Translation 2', 'Biên dịch 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELT402', 'English Translation 2', 'Biên dịch tiếng Anh 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ELT491', 'Graduation Thesis', 'Khóa luận tốt nghiệp', 5, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Anh'),
    ('ELT492', 'Graduation Thesis - English Studies', 'Khóa luận tốt nghiệp', 10, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Anh'),
    ('EMP301', 'English Morphology', 'Hình thái học tiếng Anh', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENG301', 'Advanced English Grammar', 'Ngữ pháp tiếng Anh nâng cao', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENG302', 'Advanced English Grammar', 'Ngữ pháp tiếng Anh nâng cao', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENG302c', 'Advanced English Grammar', 'Ngữ pháp tiếng Anh nâng cao', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENG303', 'Advanced English Grammar', 'Ngữ pháp tiếng Anh nâng cao', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENL111', 'Academic English 1', 'Tiếng Anh học thuật 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENL112', 'ACADEMIC ENGLISH 2', 'Tiếng Anh học thuật 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENP101', 'English Pronunciation in Use', 'Ngữ âm và âm vị học', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENP102', 'English phonetics and phonology in use', 'Thực hành ngữ âm và âm vị học tiếng Anh', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENP203', 'English phonetics and phonology', 'Ngữ âm và âm vị học tiếng Anh', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENR101', 'Reading 1 (Skillful reading & writing level 1)', 'Đọc 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENR201', 'SKILLFUL 2 - READING 2', 'Đọc 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENR301', 'Skillful 3 - Reading 3', 'Đọc 3', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENR401', 'SKILLFUL 4 - READING 4', 'Đọc 4', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENS111', 'SKILLFUL 1 - LISTENING & SPEAKING 1', 'Nghe nói 1 (Phần 1/2)', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENS121', 'SKILLFUL 1 - LISTENING & SPEAKING 2', 'Nghe nói 1 (Phần 2/2)', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENS211', 'Skillful 2 - Listening & Speaking 1', 'Nghe nói 2 (phần 1/2)', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENS221', 'Skillful 2 - Listening & Speaking 2', 'Nghe nói 2 (phần 2/2)', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENS311', 'Skillful 3 - Listening & Speaking 1', 'Nghe Nói 3 (Phần 1/2)', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENS321', 'Skillful 3 - Listening & Speaking 2', 'Nghe Nói 3 (Phần 2/2)', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENS411', 'SKILLFUL 4 - LISTENING & SPEAKING 1', 'Nghe nói 4 (Phần 1/2)', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENS411c', 'Academic Listening and Speaking 1', 'Nghe Nói học thuật 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENS421', 'SKILLFUL 4 - LISTENING & SPEAKING 2', 'Nghe nói 4 (Phần 2/2)', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENS421c', 'Academic Listening and Speaking 2', 'Nghe Nói học thuật 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENW101', 'Writing 1', 'Viết 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENW201', 'Writing 2', 'Viết 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENW301', 'Writing 3', 'Viết 3', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENW401', 'Writing 4', 'Viết 4', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENW402', 'Writing 4', 'Viết 4', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENW491', 'Writing Skill', 'Kỹ năng viết', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ENW492', 'Writing research papers', 'Kĩ năng viết bài nghiên cứu', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EOB301', 'Outcome-based Course Design in English Language Teaching', 'Thiết kế khoá học theo chuẩn đầu ra trong giảng dạy ngôn ngữ Anh', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EPC301', 'Persuasive Communication', 'Giao tiếp để thuyết phục', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EPG301', 'English Pragmatics', 'Ngữ dụng học Tiếng Anh', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EPS301', 'Professional Skills in Translation and Interpretation', 'NGHIỆP VỤ BIÊN-PHIÊN DỊCH', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ERW411', 'Read-Think-Write 1', 'Kỹ năng tư duy Đọc - Viết 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ERW412', 'English Read-Think-Write 1', 'Kỹ năng tư duy Đọc – Viết tiếng Anh 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ERW413', 'English Research Writing Skills 1', 'Kỹ năng viết nghiên cứu tiếng Anh 1', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ERW421', 'Read-Think-Write 2', 'Kỹ năng tư duy Đọc - Viết 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ERW422', 'English Read-Think-Write 2', 'Kỹ năng tư duy Đọc – Viết tiếng Anh 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ERW423', 'English Research Writing Skills 2', 'Kỹ năng viết nghiên cứu tiếng Anh 2', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ESL101', 'Sociolinguistics', 'Ngôn ngữ học xã hội', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ESL301', 'Sociolinguistics', 'Ngôn ngữ học xã hội', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('EST301', 'English Syntax', 'Cú pháp học Tiếng Anh', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ETP401', 'Language Teaching Practice', 'Thực hành giảng dạy ngôn ngữ', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ETT301', 'Understanding Language Testing', 'Phương pháp đánh giá năng lực ngôn ngữ', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('GAT301c', 'Generative AI for Educators & Teachers', 'Generative AI dành cho giáo viên', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('ICT301', 'Kỹ năng sư phạm', 'Kỹ năng sư phạm', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('LIT301', 'British & American Literature', 'Văn học Anh & Mỹ', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('LIT302', 'British and American Literature', 'Văn học Anh & Mỹ', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('LTG201', 'Introduction to linguistics', 'Dẫn luận ngôn ngữ', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('LTG202', 'Introduction to linguistics', 'Dẫn luận ngôn ngữ', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('LTG203', 'Introduction to linguistics', 'Dẫn luận ngôn ngữ', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('LTG301', 'Introduction to Linguistics', 'Dẫn luận ngôn ngữ', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('SEM101', 'Semantics', 'Ngữ nghĩa học', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    ('SEM301', 'English Semantics', 'Ngữ nghĩa học tiếng anh', 3, true, 'EN', 'EN-GEN', 'EN-GEN', 'EN-GEN,EN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Anh'),
    -- === [EN] EN-BUS: Tiếng Anh thương mại (21 môn) ===
    ('EBC301', 'Business English Communication', 'Business English Communication', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('EBC301c', 'Business English Communication', 'Giao tiếp tiếng Anh trong kinh doanh', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('EIT401', 'English Translation and Interpretation in Tourism', 'Biên – phiên dịch tiếng Anh du lịch', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENB101', 'Business writing', 'Kỹ năng viết tiếng Anh thương mại', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENB301', 'Business Writing', 'Viết trong kinh doanh', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENB302', 'Business English Writing', 'Viết tiếng Anh trong kinh doanh', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENH301', 'Business English for Hospitality Intermediate', 'Tiếng Anh Chuyên ngành Khách sạn Du lịch Trung cấp 1', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENH401', 'Business English for Hospitality - Upper Intermediate', 'Tiếng Anh Chuyên ngành Khách sạn - Du lịch Trung cấp 2', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENM111', 'BUSINESS ENGLISH - Level: Elementary 1', 'Tiếng Anh thương mại Elementary 1', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENM112', 'BUSINESS ENGLISH - Level: Elementary 1', 'Tiếng Anh thương mại Elementary 1', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENM112c', 'Business English 2', 'Tiếng Anh thương mại 2', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENM121', 'BUSINESS ENGLISH - Level: Elementary 2', 'Tiếng Anh thương mại Elementary 2', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENM201', 'BUSINESS ENGLISH - Level: Pre-Intermediate', 'Tiếng Anh thương mại', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENM211', 'BUSINESS ENGLISH - Level: Pre-Intermediate', 'Giao tiếp Tiếng Anh trong kinh doanh 1', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENM212', 'BUSINESS ENGLISH - Level: Pre-Intermediate', 'Tiếng Anh thương mại Pre-Intermediate', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENM221', 'BUSINESS ENGLISH - Level: Pre-Intermediate', 'Giao tiếp Tiếng Anh trong kinh doanh 2', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENM301', 'BUSINESS ENGLISH - Level: Intermediate', 'Tiếng Anh thương mại', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENM302', 'BUSINESS ENGLISH - Level: Intermediate', 'Tiếng Anh thương mại', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENM401', 'Upper-intermediate Business English', 'Tiếng Anh Thương mại cao cấp', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ENM402', 'Business English Level 2', 'Tiếng Anh Thương mại - Cấp 2', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    ('ETS401', 'English Translation for specific purposes', 'Biên dịch tiếng Anh chuyên ngành', 3, true, 'EN', 'EN-BUS', 'EN-BUS', 'EN-BUS,EN-GEN,BBA,IB,HM,TM', 'Chuyên ngành Tiếng Anh thương mại & Tiếng Anh chuyên ngành'),
    -- === [JP] JP-GEN: Ngôn ngữ Nhật (67 môn) ===
    ('BJP_ELE', 'Graduation Thesis/Graduation Project', 'Khóa luận tốt nghiệp/Dự án tốt nghiệp', 10, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Nhật'),
    ('BJP_GRA_ELE', 'BJP Graduation Elective', 'Học phần tốt nghiệp lựa chọn ngành Ngôn ngữ Nhật', 10, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Nhật'),
    ('JBI301', 'Basic skills of Interpreting', 'Kỹ năng phiên dịch cơ bản', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JBJ301', 'Những vấn để cơ bản về ngữ pháp tiếng Nhật - Từ lí thuyết đến thực tiễn', 'Những vấn để cơ bản về ngữ pháp tiếng Nhật - Từ lí thuyết đến thực tiễn', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JBT301', 'Basic skills of Translation', 'Kỹ năng biên dịch cơ bản', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JDC501', 'Curriculum and Instructional Design', 'Xây dựng chương trình và nội dung giảng dạy', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JGP491', 'Graduation Project - Japanese Studies', 'Dự án tốt nghiệp - Ngôn ngữ Nhật', 10, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Nhật'),
    ('JGT492', 'Graduation Thesis - Japanese Studies', 'Khóa luận tốt nghiệp - Ngôn ngữ Nhật', 10, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Nhật'),
    ('JIG301', 'Basic Issues of Japanese Grammar', 'Những vấn để cơ bản về ngữ pháp tiếng Nhật - Từ lí thuyết đến thực tiễn', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JIJ301', 'Basic Issues of Japanese lexicology & Phonetics', 'Những vấn đề cơ bản về ngữ âm và Từ vựng tiếng Nhật từ lí thuyết đến thực tiễn', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JIP301', 'Fundamentals of Phonetics, Vocabulary & Grammar - From Theory to Practice', 'Những vấn đề cơ bản về Ngữ âm, từ vựng & ngữ pháp - Từ lý thuyết đến thực tiễn', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JIS301', 'Interpreting Skills', 'Kỹ năng phiên dịch', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JIT491', 'Japanese for JLPT', 'Tiếng Nhật luyện thi JLPT', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JJL301', 'Japanese Literature', 'Văn học Nhật Bản', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JJP301', 'Japanese Phonetics and Lexicology', 'Ngữ âm học và từ vựng học tiếng Nhật', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JJS301', 'Japanese Syntax', 'Ngữ pháp học tiếng Nhật', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JJT401', 'Theory of Japanese language teaching', 'Lý thuyết về giảng dạy tiếng Nhật', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JLI301', 'Japanese Interpretation', 'Phiên dịch 1', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JLI401', 'Japanese level-up Interpretation (Bachelor of Japanese Language)', 'Thực hành phiên dịch nâng cao', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JLM401m', 'Lesson plan design and instructional materials development', 'Thiết kế giáo án và phát triển tài liệu giảng dạy', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JLP491', 'Khóa luận tốt nghiệp / Dự án tốt nghiệp', 'Khóa luận tốt nghiệp / Dự án tốt nghiệp', 10, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Nhật'),
    ('JLR301', 'Research Method', 'Phương pháp nghiên cứu', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JLR302', 'Research Method', 'Phương pháp nghiên cứu', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JLT301', 'Japanese Language Translation (Bachelor of Japanese Language)', 'Biên dịch 1', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JLT401', 'Japanese Language Translation Upper Level (Bachelor of Japanese Language)', 'Thực hành biên dịch nâng cao', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JLT491', 'Graduation Thesis (Bachelor of Japanese Language)', 'Khóa luận tốt nghiệp', 5, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Nhật'),
    ('JLT492', 'Graduation Thesis', 'Khóa luận tốt nghiệp', 10, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Nhật'),
    ('JMP501', 'Japanese language teaching methods in practice', 'Thực hành phương pháp dạy tiếng Nhật', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPC301', 'Japanese Culture and Literature (Bachelor of Japanese Language)', 'Văn hóa - văn học Nhật Bản', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD111', 'Elementary Japanese 1.1', 'Tiếng Nhật sơ cấp 1.1', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS,SE,AI,IA,IS,IC,AS,DS,RA,IT,CS-AI,CS-SEC', 'Tiếng Nhật sơ cấp (Cơ sở Ngôn ngữ Nhật & Ngoại ngữ 2 khối CNTT)'),
    ('JPD112', 'Elementary Japanese 1', 'Tiếng Nhật sơ cấp 1', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS,SE,AI,IA,IS,IC,AS,DS,RA,IT,CS-AI,CS-SEC', 'Tiếng Nhật sơ cấp (Cơ sở Ngôn ngữ Nhật & Ngoại ngữ 2 khối CNTT)'),
    ('JPD113', 'Elementary Japanese 1- A1.1', 'Tiếng Nhật sơ cấp 1-A1.1', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS,SE,AI,IA,IS,IC,AS,DS,RA,IT,CS-AI,CS-SEC', 'Tiếng Nhật sơ cấp (Cơ sở Ngôn ngữ Nhật & Ngoại ngữ 2 khối CNTT)'),
    ('JPD116', 'Elementary Japanese 1-A1/A2', 'Tiếng Nhật sơ cấp 1-A1/A2', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS,SE,AI,IA,IS,IC,AS,DS,RA,IT,CS-AI,CS-SEC', 'Tiếng Nhật sơ cấp (Cơ sở Ngôn ngữ Nhật & Ngoại ngữ 2 khối CNTT)'),
    ('JPD121', 'Elementary Japanese 1.2', 'Tiếng Nhật sơ cấp 1.2', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS,SE,AI,IA,IS,IC,AS,DS,RA,IT,CS-AI,CS-SEC', 'Tiếng Nhật sơ cấp (Cơ sở Ngôn ngữ Nhật & Ngoại ngữ 2 khối CNTT)'),
    ('JPD122', 'Elementary Japanese 2', 'Tiếng Nhật sơ cấp 2', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS,SE,AI,IA,IS,IC,AS,DS,RA,IT,CS-AI,CS-SEC', 'Tiếng Nhật sơ cấp (Cơ sở Ngôn ngữ Nhật & Ngoại ngữ 2 khối CNTT)'),
    ('JPD123', 'Elementary Japanese 1-A1.2', 'Tiếng Nhật sơ cấp 1-A1.2', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS,SE,AI,IA,IS,IC,AS,DS,RA,IT,CS-AI,CS-SEC', 'Tiếng Nhật sơ cấp (Cơ sở Ngôn ngữ Nhật & Ngoại ngữ 2 khối CNTT)'),
    ('JPD126', 'Elementary Japanese 2-A2', 'Tiếng Nhật sơ cấp 2-A2', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS,SE,AI,IA,IS,IC,AS,DS,RA,IT,CS-AI,CS-SEC', 'Tiếng Nhật sơ cấp (Cơ sở Ngôn ngữ Nhật & Ngoại ngữ 2 khối CNTT)'),
    ('JPD131', 'Elementary Japanese 2.1', 'Tiếng Nhật sơ cấp 1.3', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS,SE,AI,IA,IS,IC,AS,DS,RA,IT,CS-AI,CS-SEC', 'Tiếng Nhật sơ cấp (Cơ sở Ngôn ngữ Nhật & Ngoại ngữ 2 khối CNTT)'),
    ('JPD133', 'Elementary Japanese 1-A1/A2', 'Tiếng Nhật sơ cấp 1-A1/A2', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS,SE,AI,IA,IS,IC,AS,DS,RA,IT,CS-AI,CS-SEC', 'Tiếng Nhật sơ cấp (Cơ sở Ngôn ngữ Nhật & Ngoại ngữ 2 khối CNTT)'),
    ('JPD141', 'Elementary Japanese 2.2', 'Tiếng Nhật cơ sở 4/4', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS,SE,AI,IA,IS,IC,AS,DS,RA,IT,CS-AI,CS-SEC', 'Tiếng Nhật sơ cấp (Cơ sở Ngôn ngữ Nhật & Ngoại ngữ 2 khối CNTT)'),
    ('JPD143', 'Japanese Elememtary 2-A2/A2', 'Tiếng Nhật sơ cấp 2- A2', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS,SE,AI,IA,IS,IC,AS,DS,RA,IT,CS-AI,CS-SEC', 'Tiếng Nhật sơ cấp (Cơ sở Ngôn ngữ Nhật & Ngoại ngữ 2 khối CNTT)'),
    ('JPD216', 'Pre-Intermediate Japanese 1-A2/B1', 'Tiếng Nhật sơ trung cấp 1-A2/B1', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD222', 'Pre-Intermediate Japanese 1', 'Tiếng Nhật sơ trung cấp 1', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD223', 'Pre-Intermediate Japanese 2', 'Tiếng Nhật sơ trung cấp 2', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD224', 'Japanese Pre-Intermediate (Part 2/2', 'Tiếng Nhật sơ cấp (Phần 2/2)', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD226', 'Pre-Intermediate Japanese 2-B1', 'Tiếng Nhật sơ trung cấp 2-B1', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD316', 'Intermediate Japanese 1-B1/B2', 'Tiếng Nhật trung cấp 1-B1/B2', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD322', 'Intermediate Japanese 1', 'Tiếng Nhật trung cấp 1', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD323', 'Intermediate Japanese 2', 'Tiếng Nhật trung cấp 2', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD324', 'Intermediate Japanese 3', 'Tiếng Nhật trung cấp 3', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD325', 'Intermediate Japanese 4', 'Tiếng Nhật trung cấp 4', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD326', 'Intermediate Japanese 2-B2.1', 'Tiếng Nhật trung cấp 2-B2.1', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD336', 'Intermediate Japanese 2-B2.2', 'Tiếng Nhật trung cấp 2-B2.2', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPD346', 'Intermediate Japanese 2-B2/C1', 'Tiếng Nhật trung cấp 2-B2/C1', 6, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPE301', 'Translation in Education', 'Dịch chuyên ngành giáo dục', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPG301', 'Japanese Vocabulary and Grammar', 'Ngữ pháp và Từ vựng tiếng Nhật', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPL301', 'Japanese Literature', 'Japanese Literature', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPP301', 'Japanese Phonectics', 'Ngữ âm học', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JPT491', 'Graduation Thesis', 'Graduation Thesis', 10, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Nhật'),
    ('JPT492', 'Khóa luận tốt nghiệp', 'Khóa luận tốt nghiệp', 10, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Nhật'),
    ('JSC301', 'Japanese Culture & Japanese Studies', 'Đất nước và văn hóa Nhật Bản', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JSC301m', 'Japanese Culture & Japanese Studies', 'Đất nước và văn hóa Nhật Bản', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JST301', 'Japanese Translation and Interpretation Skills', 'Kỹ năng biên phiên dịch tiếng Nhật', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JTI301', 'Introductory Translation & Interpreting', 'Nhập môn Biên - Phiên dịch', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JTL401', 'Translation in Japanese Literature', 'Dịch Văn học Nhật Bản', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JTN301', 'Translation on international hot news', 'Dịch thông tin thời sự quốc tế', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    ('JTS301', 'Translation Skills', 'Kỹ năng biên dịch', 3, true, 'JP', 'JP-GEN', 'JP-GEN', 'JP-GEN,JP-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Nhật'),
    -- === [JP] JP-BUS: Tiếng Nhật thương mại (18 môn) ===
    ('JBP301', 'Ứng xử trong môi trường làm việc với đối tác Nhật Bản', 'Ứng xử trong môi trường làm việc với đối tác Nhật Bản', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JFE301', 'Japanese IT Fundamentals', 'Kỹ năng CNTT cơ bản của Nhật Bản', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JFT301', 'Japanese for Tourism', 'Tiếng Nhật du lịch', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JHI301', 'The International Hospitality Industry', 'Tổng quan ngành khách sạn dịch vụ quốc tế của Nhật (日本のホテル・ビジネス)', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JIS401', 'Japanese in Software', 'Tiếng Nhật CNTT trong ngành phần mềm', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JIT301', 'IT Japanese', 'Tiếng Nhật CNTT', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JIT401', 'Information Technology Japanese', 'Tiếng Nhật công nghệ thông tin', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JJB391', 'Japanese for JLPT & BJT', 'Nâng cao năng lực tiếng Nhật tổng hợp (JLPT & BJT)', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JLP301', 'Project management', 'Quản trị dự án', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JPB301', 'Japanese business language & business manner', 'Ứng xử trong môi trường làm việc với đối tác Nhật Bản', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JSC201', 'Computer System', 'Hệ thống máy tính', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JSI201', 'Information System', 'Hệ thống thông tin', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JSI501', 'Information System', 'Hệ thống thông tin', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JTD301', 'Tourism Destination of Viet Nam & Japan', 'Danh thắng du lịch của Viet Nam và Nhật Bản', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JTE301', 'Translation in Economics and Commerce', 'Dịch chuyên ngành Kinh tế - Thương mại', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JTT301', 'Translation in Tourism', 'Dịch chuyên ngành du lịch', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('JVR301', 'Japan - Viet Nam economic relations & sustainable tourism development trend', 'Quan hệ kinh tế Việt Nam - Nhật Bản và xu hướng phát triển du lịch bền vững', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    ('SSC103', 'Business Communication (Bachelor of Japanese Language)', 'Kỹ năng giao tiếp', 3, true, 'JP', 'JP-BUS', 'JP-BUS', 'JP-BUS,JP-GEN,SE', 'Chuyên ngành Tiếng Nhật thương mại, CNTT (BrSE) & Du lịch'),
    -- === [KR] KR-GEN: Ngôn ngữ Hàn Quốc (55 môn) ===
    ('BKR_ELE', 'Elective', 'Học phần lựa chọn', 10, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Hàn Quốc'),
    ('BKR_GRA_ELE', 'Graduation Elective', 'Học phần tốt nghiệp lựa chọn ngành Ngôn ngữ Hàn', 10, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Hàn Quốc'),
    ('BKR_GRA_ELE_K22', 'BKR_GRA_ELE_K22', 'Học phần tốt nghiệp lựa chọn ngành Ngôn ngữ Hàn Quốc', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Hàn Quốc'),
    ('IKL001', 'Nhập môn tiếng Hàn', 'Nhập môn tiếng Hàn', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KAW401', 'Advanced Korean Writing', 'Viết tiếng Hàn nâng cao', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KAW402', 'Academic Korean Writing', 'Viết tiếng Hàn học thuật', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KIL301', 'Introduction to Korean linguistics', 'Dẫn luận ngôn ngữ học tiếng Hàn', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KIL301m', 'Introduction to Korean linguistics', 'Dẫn luận ngôn ngữ học tiếng Hàn', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KIT491', 'Korean for Topik', 'Tiếng Hàn tổng hợp nâng cao', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KLC301', 'Chinese characters in Korean', 'Hán tự tiếng Hàn', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KLC401', 'Chinese characters in Korean', 'Hán tự tiếng Hàn', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KLD401', 'Lesson Design in Korean Language Teaching', 'Thiết kế bài giảng trong giảng dạy tiếng Hàn', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KLE301', 'Korean Literature', 'Văn học Hàn Quốc', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KLI311', 'Interpretation 1', 'Phiên dịch 1', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KLI321', 'Interpretation 2', 'Phiên dịch 2', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KLP401', 'Korean Language Practice', 'Thực hành tiếng Hàn nâng cao', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KLR301', 'Scientific Research Methods', 'Phương pháp nghiên cứu khoa học', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KLR301c', 'Scientific Research Methods', 'Phương pháp nghiên cứu khoa học', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KLT311', 'Translation 1', 'Biên dịch 1', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KLT321', 'Translation 2', 'Biên dịch 2', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KOR201', 'KOR201', 'KOR201', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KOR311', 'Intermediate Korean Language 1', 'Hàn ngữ trung cấp 1', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KOR321', 'Intermediate Korean Language 2', 'Hàn ngữ trung cấp 2', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KOR411', 'Intermediate Korean Language 3', 'Hàn ngữ trung cấp 3', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KOS301', 'Korean Studies', 'Đất nước học Hàn Quốc', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KOS301m', 'Đất nước học Hàn Quốc', 'Korean Studies', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KPR301', 'Phonetics', 'Ngữ âm học', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KPS301', 'Korean language Pedagogical Skills', 'Kỹ năng sư phạm tiếng Hàn', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRC301', 'Korean Culture', 'Văn hóa Hàn Quốc', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRG301', 'Korean Syntax and Morphology', 'Cú pháp học và hình thái học tiếng Hàn', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRH301', 'Korean History', 'Korean History', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL101', 'Elementary Korean 1', 'Tiếng Hàn sơ cấp 1', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL112', 'Elementary Korean 1', 'Tiếng Hàn sơ cấp 1', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL113', 'Elementary Korean 1', 'Tiếng Hàn sơ cấp 1', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL122', 'Elementary Korean 2', 'Tiếng Hàn sơ cấp 2', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL123', 'Elementary Korean 2', 'Tiếng Hàn sơ cấp 2', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL201', 'Elementary Korean 2', 'Tiếng Hàn sơ cấp 2', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL212', 'Elementary Korean 3', 'Tiếng Hàn sơ cấp 3', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL222', 'Elementary Korean 4', 'Tiếng Hàn sơ cấp 4', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL311', 'Intermediate Korean 1', 'Tiếng Hàn trung cấp 1', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL312', 'Intermediate Korean 1', 'Tiếng Hàn trung cấp 1', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL321', 'Intermediate Korean 2', 'Tiếng Hàn trung cấp 2', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL322', 'Intermediate Korean 2', 'Tiếng Hàn trung cấp 2', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL402', 'Intermediate Korean 3', 'Tiếng Hàn trung cấp 3', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL411', 'Intermediate Korean 3', 'Tiếng Hàn trung cấp 3', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL421', 'Intermediate Korean 4', 'Tiếng Hàn trung cấp 4', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL502', 'Advanced Korean 1', 'Tiếng Hàn cao cấp 1', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL511', 'Advanced Korean 1', 'Tiếng Hàn cao cấp 1', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRL521', 'Advanced Korean 2', 'Tiếng Hàn cao cấp 2', 6, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRP301', 'Korean Phonology and Phonetics in use', 'Âm vị học và Thực hành ngữ âm tiếng Hàn', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KRP491', 'Graduation Project', 'Đồ án tốt nghiệp', 10, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Hàn Quốc'),
    ('KRT491', 'Graduation Thesis', 'Khóa luận tốt nghiệp', 10, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Hàn Quốc'),
    ('KST401', 'Sight Translation in Korean', 'Đọc dịch tiếng Hàn', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KTM401', 'Korean language teaching methods Practice', 'Thiết kế chương trình giảng dạy tiếng Hàn', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    ('KTM401m', 'Practice Korean language teaching methods', 'Thực hành phương pháp giảng dạy tiếng Hàn', 3, true, 'KR', 'KR-GEN', 'KR-GEN', 'KR-GEN,KR-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Hàn Quốc'),
    -- === [KR] KR-BUS: Tiếng Hàn thương mại (12 môn) ===
    ('KBC401', 'Văn hoá kinh doanh Hàn Quốc', 'Văn hoá kinh doanh Hàn Quốc', 3, true, 'KR', 'KR-BUS', 'KR-BUS', 'KR-BUS,KR-GEN', 'Chuyên ngành Tiếng Hàn thương mại & Du lịch - Dịch vụ'),
    ('KBL401', 'Business Korean', 'Tiếng Hàn thương mại', 3, true, 'KR', 'KR-BUS', 'KR-BUS', 'KR-BUS,KR-GEN', 'Chuyên ngành Tiếng Hàn thương mại & Du lịch - Dịch vụ'),
    ('KCC401', 'Korean Company Culture', 'Văn hoá doanh nghiệp Hàn Quốc', 3, true, 'KR', 'KR-BUS', 'KR-BUS', 'KR-BUS,KR-GEN', 'Chuyên ngành Tiếng Hàn thương mại & Du lịch - Dịch vụ'),
    ('KCL401', 'Korean for Communication and Logistics', 'Tiếng Hàn truyền thông và logictics', 3, true, 'KR', 'KR-BUS', 'KR-BUS', 'KR-BUS,KR-GEN', 'Chuyên ngành Tiếng Hàn thương mại & Du lịch - Dịch vụ'),
    ('KEG301', 'Economic Geography of Korea', 'Địa lý kinh tế Hàn Quốc', 3, true, 'KR', 'KR-BUS', 'KR-BUS', 'KR-BUS,KR-GEN', 'Chuyên ngành Tiếng Hàn thương mại & Du lịch - Dịch vụ'),
    ('KGT401', 'Tour guide training (Korean)', 'Thực hành hướng dẫn tại điểm tham quan (Tiếng Hàn)', 3, true, 'KR', 'KR-BUS', 'KR-BUS', 'KR-BUS,KR-GEN', 'Chuyên ngành Tiếng Hàn thương mại & Du lịch - Dịch vụ'),
    ('KLB401', 'Business Korean', 'Dịch nâng cao tiếng Hàn kinh tế thương mại', 3, true, 'KR', 'KR-BUS', 'KR-BUS', 'KR-BUS,KR-GEN', 'Chuyên ngành Tiếng Hàn thương mại & Du lịch - Dịch vụ'),
    ('KOI401', 'Office Informatics in Korean', 'Tin học văn phòng Hàn Quốc', 3, true, 'KR', 'KR-BUS', 'KR-BUS', 'KR-BUS,KR-GEN', 'Chuyên ngành Tiếng Hàn thương mại & Du lịch - Dịch vụ'),
    ('KOT401', 'Korean for Tourism', 'Tiếng Hàn hướng dẫn du lịch', 3, true, 'KR', 'KR-BUS', 'KR-BUS', 'KR-BUS,KR-GEN', 'Chuyên ngành Tiếng Hàn thương mại & Du lịch - Dịch vụ'),
    ('KRE301', 'Korean Economy', 'Kinh tế Hàn Quốc', 3, true, 'KR', 'KR-BUS', 'KR-BUS', 'KR-BUS,KR-GEN', 'Chuyên ngành Tiếng Hàn thương mại & Du lịch - Dịch vụ'),
    ('KRH401', 'Korean for Restaurants and Hotels', 'Tiếng Hàn trong nhà hàng khách sạn', 3, true, 'KR', 'KR-BUS', 'KR-BUS', 'KR-BUS,KR-GEN', 'Chuyên ngành Tiếng Hàn thương mại & Du lịch - Dịch vụ'),
    ('KTG401', 'Tourism geography of Korea', 'Địa lý du lịch Hàn Quốc', 3, true, 'KR', 'KR-BUS', 'KR-BUS', 'KR-BUS,KR-GEN', 'Chuyên ngành Tiếng Hàn thương mại & Du lịch - Dịch vụ'),
    -- === [CN] CN-GEN: Ngôn ngữ Trung Quốc (51 môn) ===
    ('BCH_GRA_ELE', 'Elective Graduation course', 'Học phần tốt nghiệp lựa chọn ngành Ngôn ngữ Trung Quốc', 10, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Trung Quốc'),
    ('BCH_GRA_ELE_K22', 'Elective Graduation course', 'Học phần tốt nghiệp lựa chọn ngành Ngôn ngữ Trung Quốc', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Khóa luận / Đồ án tốt nghiệp Ngôn ngữ Trung Quốc'),
    ('CAS401', 'Khẩu ngữ tiếng Trung nâng cao', 'Inter-advanced Chinese speaking', 6, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CAV301', 'Chinese Advanced Audio-Visual Listening & Speaking 1', 'Kỹ năng nghe nhìn nói tiếng Trung Quốc nâng cao 1', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CAV401', 'Chinese Advanced Audio-Visual Listening & Speaking 2', 'Kỹ năng nghe nhìn nói tiếng Trung Quốc nâng cao 2', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CCC501', 'Classical Chinese Language', 'Hán ngữ cổ đại', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CCL401', 'Chinese Literature', 'Văn học Trung Quốc', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CCS401', 'Chinese Country Studies', 'Đất nước học Trung Quốc', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CCT401', 'Chinese Translation and Interpretation 1', 'Biên- phiên dịch 1', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CCT402', 'Chinese Translation and Interpretation 2', 'Biên- phiên dịch 2', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CCV501', 'Contrastive Linguistics: Chinese–Vietnamese', 'Đối chiếu Trung Việt', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHC401', 'Văn Hóa Trung Quốc', 'Văn Hóa Trung Quốc', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHG401', 'Chinese Grammar', 'Ngữ pháp tiếng Trung Quốc', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHG401c', 'Chinese Grammar', 'Ngữ pháp tiếng Trung Quốc', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHI101', 'Tiếng Trung tổng hợp 1', 'Integrated Chinese 1', 6, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHI111', 'Intergrated Chinese 1', 'Tiếng Trung tổng hợp 1', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHI121', 'Intergrated Chinese 2', 'Tiếng Trung tổng hợp 2', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHI211', 'Intergrated Chinese 2', 'Tiếng Trung tổng hợp 2', 6, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHI221', 'Intergrated Chinese 3', 'Tiếng Trung tổng hợp 3', 6, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHI311', 'Intergrated Chinese 3', 'Tiếng Trung tổng hợp 3', 6, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHI321', 'Intergrated Chinese 4', 'Tiếng Trung Tổng hợp 4', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHI331', 'Integrated Chinese 5', 'Tiếng Trung tổng hợp 5', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHI401', 'Integrated Chinese 6', 'Tiếng Trung tổng hợp 6', 6, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHI411', 'Intergrated Chinese 6', 'Tiếng Trung tổng hợp 6', 6, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHI421', 'Intergrated Chinese 7', 'Tiếng Trung tổng hợp 7', 6, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHN111', 'Elementary Chinese1', 'Hán ngữ sơ cấp 1', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS,BBA,DM,IB,EC,HM,TM,SCM,MMC,PR', 'Tiếng Trung sơ cấp (Cơ sở Ngôn ngữ Trung & Ngoại ngữ 2 khối Kinh tế/Truyền thông)'),
    ('CHN113', 'Elementary Chinese 1', 'Hán ngữ sơ cấp 1', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS,BBA,DM,IB,EC,HM,TM,SCM,MMC,PR', 'Tiếng Trung sơ cấp (Cơ sở Ngôn ngữ Trung & Ngoại ngữ 2 khối Kinh tế/Truyền thông)'),
    ('CHN121', 'Chinese Elementary 2', 'Hán ngữ sơ cấp 2', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS,BBA,DM,IB,EC,HM,TM,SCM,MMC,PR', 'Tiếng Trung sơ cấp (Cơ sở Ngôn ngữ Trung & Ngoại ngữ 2 khối Kinh tế/Truyền thông)'),
    ('CHN122', 'Elementary Chinese2', 'Hán ngữ sơ cấp 2', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS,BBA,DM,IB,EC,HM,TM,SCM,MMC,PR', 'Tiếng Trung sơ cấp (Cơ sở Ngôn ngữ Trung & Ngoại ngữ 2 khối Kinh tế/Truyền thông)'),
    ('CHN123', 'Elementary Chinese 2', 'Hán ngữ sơ cấp 2', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS,BBA,DM,IB,EC,HM,TM,SCM,MMC,PR', 'Tiếng Trung sơ cấp (Cơ sở Ngôn ngữ Trung & Ngoại ngữ 2 khối Kinh tế/Truyền thông)'),
    ('CHN132', 'Elementary Chinese 3', 'Hán ngữ sơ cấp 3', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS,BBA,DM,IB,EC,HM,TM,SCM,MMC,PR', 'Tiếng Trung sơ cấp (Cơ sở Ngôn ngữ Trung & Ngoại ngữ 2 khối Kinh tế/Truyền thông)'),
    ('CHS111', 'Chinese speaking 1', 'Khẩu ngữ tiếng Trung 1', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHS121', 'Chinese speaking 2', 'Khẩu ngữ tiếng Trung 2', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHS201', 'Chinese Speaking 3', 'Khẩu ngữ tiếng Trung 3', 6, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHS211', 'Chinese speaking 3A', 'Khẩu ngữ tiếng Trung 3A', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHS301', 'Chinese Speaking 4', 'Khẩu ngữ tiếng Trung 4', 6, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CHS401', 'Chinese Speaking 5', 'Khẩu ngữ tiếng Trung 5', 6, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CIC101', 'Intensive Chinese 1', 'Tiếng Trung Quốc tổng hợp 1', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CIC102', 'Intensive Chinese 2', 'Tiếng Trung Quốc tổng hợp 2', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CIC301', 'Intensive Chinese 3', 'Tiếng Trung Quốc tổng hợp 3', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CIC302', 'Intensive Chinese 4', 'Tiếng Trung Quốc tổng hợp 4', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CIC303', 'CIC303', 'Tiếng Trung Quốc tổng hợp 5', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CIC401', 'Advanced Integrated Chinese', 'Tiếng Trung Quốc tổng hợp nâng cao', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CLS101', 'Chinese Listening & Speaking Skills 1', 'Kỹ năng nghe-nói tiếng Trung Quốc 1', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CLS201', 'Chinese Listening & Speaking Skills 2', 'Kỹ năng nghe - nói tiếng Trung Quốc 2', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CLS301', 'Chinese Listening & Speaking Skills 3', 'Kỹ năng nghe - nói tiếng Trung Quốc 3', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CPC001', 'Preparatory Chinese', 'Tiếng Trung tiền đề', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CPL401', 'Phonetics - Lexicology - Chinese Character', 'Ngữ âm- Từ vựng- Hán tự', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CRW101', 'Chinese Reading & Writing Skills 1', 'Kỹ năng đọc - viết tiếng Trung Quốc 1', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CRW201', 'Chinese Reading & Writing Skills 2', 'Kỹ năng đọc - viết tiếng Trung Quốc 2', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    ('CRW301', 'Chinese Reading & Writing Skills 3', 'Kỹ năng đọc - viết tiếng Trung Quốc 3', 3, true, 'CN', 'CN-GEN', 'CN-GEN', 'CN-GEN,CN-BUS', 'Cơ sở & Chuyên ngành Ngôn ngữ Trung Quốc'),
    -- === [CN] CN-BUS: Tiếng Trung thương mại (7 môn) ===
    ('CBC401', 'Chinese Business Correspondence', 'Tiếng Trung Quốc thư tín thương mại', 3, true, 'CN', 'CN-BUS', 'CN-BUS', 'CN-BUS,CN-GEN', 'Chuyên ngành Tiếng Trung thương mại'),
    ('CCI401', 'Intercultural Communication in Chinese Contexts', 'Giao tiếp liên ngôn ngữ văn hóa', 3, true, 'CN', 'CN-BUS', 'CN-BUS', 'CN-BUS,CN-GEN', 'Chuyên ngành Tiếng Trung thương mại'),
    ('ECN101', 'Integrated Chinese 1', 'Tiếng Trung Tổng hợp 1', 6, true, 'CN', 'CN-BUS', 'CN-BUS', 'CN-BUS,CN-GEN', 'Chuyên ngành Tiếng Trung thương mại'),
    ('ECN211', 'Integrated Chinese 2', 'Tiếng Trung tổng hợp 2', 6, true, 'CN', 'CN-BUS', 'CN-BUS', 'CN-BUS,CN-GEN', 'Chuyên ngành Tiếng Trung thương mại'),
    ('ECN221', 'Integrated Chinese 3', 'Tiếng Trung tổng hợp 3', 6, true, 'CN', 'CN-BUS', 'CN-BUS', 'CN-BUS,CN-GEN', 'Chuyên ngành Tiếng Trung thương mại'),
    ('ECN311', 'Integrated Chinese 4', 'Tiếng Trung tổng hợp 4', 6, true, 'CN', 'CN-BUS', 'CN-BUS', 'CN-BUS,CN-GEN', 'Chuyên ngành Tiếng Trung thương mại'),
    ('ECN321', 'Integrated Chinese 5', 'Tiếng Trung tổng hợp 5', 3, true, 'CN', 'CN-BUS', 'CN-BUS', 'CN-BUS,CN-GEN', 'Chuyên ngành Tiếng Trung thương mại'),
    -- === KHỐI ĐẠI CƯƠNG & BẮT BUỘC CHUNG TOÀN TRƯỜNG (GEN - COMMON: 81 môn) ===
    ('BUC001', 'Học kỳ nước ngoài_Burapha University', 'Học kỳ nước ngoài_Burapha University', 3, true, 'BA', 'IB', 'COMMON', 'ALL', 'Học kỳ nước ngoài (Overseas Study Exchange)'),
    ('COV111', 'Vietchess 1', 'Cờ vua 1', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Giáo dục thể chất, Quốc phòng & Định hướng'),
    ('COV121', 'Vietchess 2', 'Cờ vua 2', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Giáo dục thể chất, Quốc phòng & Định hướng'),
    ('COV131', 'Vietchess 3', 'Vietchess 3', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Giáo dục thể chất, Quốc phòng & Định hướng'),
    ('CSI102', 'Introduction to Informatics', 'Nhập môn tin học (Công dân số)', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('DBA103', 'Traditional musical instrument', 'Nhạc cụ truyền thống - Đàn Bầu', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('DET101c', 'Design Thinking', 'Tư duy thiết kế', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('DNG103', 'Nhạc cụ truyền thống', 'Đàn nguyệt', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('DPU001', 'Học kỳ nước ngoài_Dhurakij Pundit University – Thailand', 'Học kỳ nước ngoài_Dhurakij Pundit University – Thailand', 3, true, 'BA', 'IB', 'COMMON', 'ALL', 'Học kỳ nước ngoài (Overseas Study Exchange)'),
    ('DSA103', 'Nhạc cụ truyền thống', 'Sáo trúc', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('DTB103', 'Traditional musical instrument', 'Nhạc cụ truyền thống- Đàn Tỳ bà', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('DTR103', 'Nhạc cụ truyền thống', 'Đàn Tranh', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('ĐBA102', 'Traditional musical instrument', 'Nhạc cụ truyền thống-Đàn Bầu', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('ĐNG102', 'Traditional Musical Instrument', 'Nhạc cụ truyền thống - Đàn Nguyệt', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('ĐSA101', 'Nhạc cụ dân tộc - Sáo trúc', 'Nhạc cụ dân tộc - Sáo trúc', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('ĐSA102', 'Traditional musical instrument', 'Nhạc cụ truyền thống', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('ĐTB102', 'Traditional music instrument', 'Nhạc cụ truyền thống - Đàn Tỳ bà', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('ĐTB103', 'Traditional Musical Instrument', 'Nhạc cụ truyền thống - Đàn Tỳ bà', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('ĐTR101', 'Nhạc cụ dân tộc - Đàn tranh', 'Nhạc cụ dân tộc - Đàn tranh', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('ĐTR102', 'Traditional Musical Instrument', 'Nhạc cụ truyền thống - Đàn Tranh', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('ENT001', 'Topnotch Fundamental', 'Topnotch Fundamental', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('ENT103', 'Topnotch 1', 'Topnotch 1', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('ENT104', 'Topnotch 1', 'Topnotch 1', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('ENT203', 'Topnotch 2', 'Topnotch 2', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('ENT303', 'Topnotch 3', 'Topnotch 3', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('ENT304', 'ENGLISH 4', 'Tiếng Anh 4', 6, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('ENT403', 'Summit 1', 'Summit 1', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('ENT404', 'English 5 (Summit 1)', 'Tiếng Anh 5', 6, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('ENT503', 'Summit 2', 'Summit 2', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('ENW492c', 'Academic Writing Skills', 'Kỹ năng viết học thuật', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Kỹ năng viết học thuật & Phương pháp nghiên cứu'),
    ('ENW493c', 'Research Methods & Academic Writing Skills', 'Phuong pháp nghiên cứu & Kỹ năng viết học thuật', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Kỹ năng viết học thuật & Phương pháp nghiên cứu'),
    ('EPE101', 'Professional Ethics', 'Professional Ethics', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('EPE301c', 'Professional Ethics', 'Đạo đức trong công việc', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('FE-000001', 'Free Elective 1', 'Môn tự chọn 1', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Tự chọn tự do (Free Electives)'),
    ('FE-000002', 'Free Elective 2', 'Môn tự chọn 2', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Tự chọn tự do (Free Electives)'),
    ('FE-000003', 'Free Elective 3', 'Môn tự chọn 3', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Tự chọn tự do (Free Electives)'),
    ('FE-000004', 'Free Elective 4', 'Môn tự chọn 4', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Tự chọn tự do (Free Electives)'),
    ('FUN131b', 'Becoming a Digital Citizen', 'Công dân số', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('FUN131x', 'Becoming a Digital Citizen', 'Công dân số', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('GDQP', 'Military Education', 'Giáo dục quốc phòng', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Giáo dục thể chất, Quốc phòng & Định hướng'),
    ('HCM201', 'Tư tưởng HCM', 'Tư tưởng HCM', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Lý luận chính trị'),
    ('HCM202', 'HCM Ideology', 'Tư tưởng Hồ Chí Minh', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Lý luận chính trị'),
    ('HKL001', 'HELP Kuala Lumpur Malaysia University', 'Đại học HELP Kuala Lumpur Malaysia', 3, true, 'BA', 'IB', 'COMMON', 'ALL', 'Học kỳ nước ngoài (Overseas Study Exchange)'),
    ('IFT201c', 'Innovation and Future thinking', 'Tư duy kiến tạo tương lai', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('KBU001', 'Học kỳ nước ngoài_Kasem Bundit University', 'Học kỳ nước ngoài_Kasem Bundit University', 3, true, 'BA', 'IB', 'COMMON', 'ALL', 'Học kỳ nước ngoài (Overseas Study Exchange)'),
    ('LCI001', 'Lapu-Lapu Cebu International College', 'Lapu-Lapu Cebu International College', 3, true, 'BA', 'IB', 'COMMON', 'ALL', 'Học kỳ nước ngoài (Overseas Study Exchange)'),
    ('LSC201c', 'Leading Sustainable Community Transformation', 'Phát triển cộng đồng bền vững', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('LUK1', 'Little UK 1', 'Little UK 1', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('LUK2', 'Little UK 2', 'Little UK 2', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('LUK3', 'Little UK 3', 'Little UK 3', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('LUK4', 'Little UK 4', 'Little UK 4', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('MLN101', 'Principles of Marxism - Leninism', 'Những nguyên lý cơ bản của Chủ nghĩa Mác Lê nin', 5, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Lý luận chính trị'),
    ('MLN111', 'Philosophy of Marxism – Leninism', 'Triết học Mác-Lênin', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Lý luận chính trị'),
    ('MLN121', 'Political economics of Marxism – Leninism', 'Kinh tế chính trị Mác-Lê-nin', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Lý luận chính trị'),
    ('MLN122', 'Political economics of Marxism – Leninism', 'Kinh tế chính trị Mác-Lênin', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Lý luận chính trị'),
    ('MLN131', 'Scientific socialism', 'Chủ nghĩa xã hội khoa học', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Lý luận chính trị'),
    ('MNL111', 'Philosophy of Marxism – Leninism', 'Triết học Mác - Lê-nin', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Lý luận chính trị'),
    ('MNL122', 'Political economics of Marxism-Leninism', 'Kinh tế chính trị Mác- Lê-nin', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Lý luận chính trị'),
    ('MNL131', 'Scientific socialism', 'Chủ nghĩa xã hội khoa học', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Lý luận chính trị'),
    ('NIM001', 'Nanyang Institute of Management Singapore University', 'Đại học Nanyang Institute of Management Singapore', 3, true, 'BA', 'IB', 'COMMON', 'ALL', 'Học kỳ nước ngoài (Overseas Study Exchange)'),
    ('OJT', 'On the Job training', 'On the Job training', NULL, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Thực tập doanh nghiệp (On the Job Training - OJT)'),
    ('OS001', 'Tiếng anh HKNN', 'Tiếng anh HKNN', 3, true, 'BA', 'IB', 'COMMON', 'ALL', 'Học kỳ nước ngoài (Overseas Study Exchange)'),
    ('OTP101', 'Orientaiton and General Training Program', 'Định hướng & Rèn luyện tập trung', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Giáo dục thể chất, Quốc phòng & Định hướng'),
    ('PNU001', 'Học kỳ nước ngoài_Philippines', 'Học kỳ nước ngoài_Philippines', 3, true, 'BA', 'IB', 'COMMON', 'ALL', 'Học kỳ nước ngoài (Overseas Study Exchange)'),
    ('SSA101', 'Academic skills', 'Kỹ năng học thuật', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('SSG101', 'WORKING IN GROUPS', 'WORKING IN GROUPS', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('SSG103', 'Communication and In-group working skills', 'Communication and In-group working skills', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('SSG104', 'Communication and In-Group Working Skills', 'Kỹ năng giao tiếp và cộng tác', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('SSG105', 'Communication and In-Group Working Skills', 'Kỹ năng giao tiếp và cộng tác', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('SSL101', 'Academic Skills for University Success', 'Kỹ năng học tập đại học', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('SSL101c', 'Academic Skills for University Success', 'Kỹ năng học tập đại học', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Kỹ năng mềm, Tư duy & Công dân số'),
    ('TMI101', 'Traditional musical instrument', 'Nhạc cụ truyền thống', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('TRG103', 'Traditional Musical Instrument', 'Nhạc cụ truyền thống - Trống dân tộc', 3, true, 'IT', 'GD', 'COMMON', 'ALL', 'Đại cương - Nhạc cụ truyền thống'),
    ('TRS401', 'English 4 (University success)', 'Tiếng Anh 4', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('TRS501', 'English 5 (University success)', 'Tiếng Anh 5', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('TRS601', 'English 6 (University success)', 'Tiếng Anh 6', 3, true, 'EN', 'EN-GEN', 'COMMON', 'ALL', 'Đại cương - Tiếng Anh nền tảng (Preparatory English)'),
    ('VNR201', 'Revolutionary line of CPV', 'Đường lối cách mạng của Đảng cộng sản Việt Nam', 3, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Lý luận chính trị'),
    ('VNR202', 'History of CPV', 'Lịch sử Đảng Cộng sản Việt Nam', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Lý luận chính trị'),
    ('VOV114', 'Vovinam 1/3', 'Vovinam 1/3', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Giáo dục thể chất, Quốc phòng & Định hướng'),
    ('VOV124', 'Vovinam 2/3', 'Vovinam 2/3', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Giáo dục thể chất, Quốc phòng & Định hướng'),
    ('VOV134', 'Vovinam 3/3', 'Vovinam 3/3', 2, true, 'BA', 'BBA', 'COMMON', 'ALL', 'Đại cương - Giáo dục thể chất, Quốc phòng & Định hướng')
;

-- ============================================================================
-- 9B. UPSERT INTO TAXONOMY.COURSE (Aligned 100% with ERD Image 4)
-- ============================================================================
INSERT INTO "Taxonomy"."Course" (
    "CourseCode", "CourseName", "Description", "CreditCount",
    "IsActive", "CreatedByStaffId", "UpdatedByStaffId", "CreatedAt", "UpdatedAt"
)
SELECT
    tc."CourseCode",
    tc."CourseName",
    tc."Description",
    tc."CreditCount",
    tc."IsActive",
    (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
    (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
FROM temp_courses tc
ON CONFLICT ("CourseCode") DO UPDATE
SET "CourseName" = EXCLUDED."CourseName",
    "Description" = EXCLUDED."Description",
    "CreditCount" = EXCLUDED."CreditCount",
    "IsActive" = EXCLUDED."IsActive",
    "UpdatedByStaffId" = EXCLUDED."UpdatedByStaffId",
    "UpdatedAt" = CURRENT_TIMESTAMP;

-- ============================================================================
-- 10. SEED TAXONOMY.CURRICULA (41 Catalog Curricula for 41 Specializations)
--     No extra ALTER TABLE - Keeps exact ERD columns
-- ============================================================================
INSERT INTO "Taxonomy"."Curricula" (
    "SpecializationId", "CurriculumCode", "CurriculumName", "Description",
    "EffectiveFromYear", "EffectiveToYear", "IsActive", "CreatedAt", "UpdatedAt"
)
SELECT
    s."SpecializationId",
    'CURR_' || s."SpecializationCode",
    'Khung chương trình ' || s."SpecializationName",
    'Danh mục các môn học thuộc chuyên ngành ' || s."SpecializationName" || ' (' || s."SpecializationCode" || ').',
    2021,
    NULL,
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
FROM "Taxonomy"."Specializations" s
ON CONFLICT ("SpecializationId", "CurriculumCode") DO UPDATE
SET "CurriculumName" = EXCLUDED."CurriculumName",
    "Description" = EXCLUDED."Description",
    "EffectiveFromYear" = EXCLUDED."EffectiveFromYear",
    "IsActive" = TRUE,
    "UpdatedAt" = CURRENT_TIMESTAMP;

-- ============================================================================
-- 11. SEED TAXONOMY.CURRICULUMCOURSES
--     Catalog-based Curriculum: Maps which courses belong to SE, IA, AI, etc.
--     SemesterNumber = 0 (Unassigned / Catalog mode)
--     No extra ALTER TABLE - Keeps exact ERD columns
-- ============================================================================
INSERT INTO "Taxonomy"."CurriculumCourses" (
    "CurriculumId", "CourseId", "SemesterNumber", "IsRequired", "DisplayOrder", "CreatedAt"
)
SELECT
    curr."CurriculumId",
    c."CourseId",
    0 AS "SemesterNumber",
    CASE
        WHEN tc."CourseCode" ~ 'ELE|^FE-' OR tc."CourseCategory" ILIKE '%tự chọn%' THEN FALSE
        ELSE TRUE
    END AS "IsRequired",
    ROW_NUMBER() OVER (
        PARTITION BY curr."CurriculumId"
        ORDER BY
            CASE WHEN tc."CourseScope" = 'COMMON' THEN 2 ELSE 1 END,
            tc."CourseCode"
    ) AS "DisplayOrder",
    CURRENT_TIMESTAMP
FROM temp_courses tc
INNER JOIN "Taxonomy"."Specializations" s
    ON s."SpecializationCode" = tc."MajorCode"
    OR s."SpecializationCode" = ANY(string_to_array(tc."RelatedMajors", ','))
    OR tc."RelatedMajors" = 'ALL'
INNER JOIN "Taxonomy"."Curricula" curr
    ON curr."SpecializationId" = s."SpecializationId"
INNER JOIN "Taxonomy"."Course" c
    ON c."CourseCode" = tc."CourseCode"
ON CONFLICT ("CurriculumId", "CourseId") DO UPDATE
SET "SemesterNumber" = EXCLUDED."SemesterNumber",
    "IsRequired" = EXCLUDED."IsRequired",
    "DisplayOrder" = EXCLUDED."DisplayOrder";

-- ============================================================================
-- 12. [NHÓM 1] SEED INTERACTION.REPUTATIONRULES (System Master Data)
--     Required because ReputationTransactions.ReputationRuleId is NOT NULL
-- ============================================================================
WITH raw_rules ("RuleCode", "RuleName", "EventType", "PointsDelta", "DailyLimit", "Description") AS (
    VALUES
        ('QUESTION_CREATED', 'Đặt câu hỏi học thuật mới', 'QUESTION_CREATE', 2, 10, 'Thưởng điểm khi sinh viên đặt câu hỏi mới hợp lệ trên diễn đàn.'),
        ('QUESTION_UPVOTED', 'Câu hỏi nhận được Upvote', 'QUESTION_UPVOTE', 5, 50, 'Thưởng điểm cho tác giả khi câu hỏi được thành viên khác đánh giá hữu ích.'),
        ('QUESTION_DOWNVOTED', 'Câu hỏi bị Downvote', 'QUESTION_DOWNVOTE', -2, NULL, 'Trừ điểm khi câu hỏi bị đánh giá chất lượng kém hoặc không rõ ràng.'),
        ('ANSWER_CREATED', 'Đóng góp câu trả lời', 'ANSWER_CREATE', 2, 20, 'Thưởng điểm khuyến khích khi tham gia giải đáp thắc mắc cho sinh viên khác.'),
        ('ANSWER_UPVOTED', 'Câu trả lời nhận được Upvote', 'ANSWER_UPVOTE', 10, 100, 'Thưởng điểm khi câu trả lời nhận được bầu chọn hữu ích từ cộng đồng.'),
        ('ANSWER_DOWNVOTED', 'Câu trả lời bị Downvote', 'ANSWER_DOWNVOTE', -2, NULL, 'Trừ điểm khi câu trả lời bị đánh giá sai lệch hoặc không mang tính xây dựng.'),
        ('ANSWER_ACCEPTED', 'Câu trả lời được chọn là Best Answer', 'ANSWER_ACCEPT', 15, NULL, 'Thưởng điểm cho tác giả có câu trả lời giải quyết đúng trọng tâm của người hỏi.'),
        ('ANSWER_MOD_VERIFIED', 'Câu trả lời được Moderator xác thực', 'ANSWER_VERIFY', 20, NULL, 'Thưởng điểm đặc biệt khi câu trả lời được Kiểm duyệt viên hoặc Giảng viên xác nhận chuẩn xác.'),
        ('MATERIAL_PUBLISHED', 'Chia sẻ tài liệu học tập được duyệt', 'MATERIAL_PUBLISH', 10, 30, 'Thưởng điểm khi đăng tải tài liệu học tập (StudyMaterial) đạt chuẩn.'),
        ('MATERIAL_UPVOTED', 'Tài liệu học tập nhận được Upvote', 'MATERIAL_UPVOTE', 5, 50, 'Thưởng điểm khi tài liệu chia sẻ được cộng đồng đánh giá cao.'),
        ('COURSE_REVIEW_PUBLISHED', 'Viết đánh giá môn học (Course Review)', 'COURSE_REVIEW_PUBLISH', 5, 15, 'Thưởng điểm khi chia sẻ kinh nghiệm học và survival tips cho môn học.'),
        ('ARTICLE_PUBLISHED', 'Đăng tải bài viết học thuật (Article)', 'ARTICLE_PUBLISH', 10, 20, 'Thưởng điểm khi xuất bản bài viết chia sẻ kiến thức chuyên sâu.'),
        ('WORKFLOW_PUBLISHED', 'Xây dựng lộ trình học tập (Workflow)', 'WORKFLOW_PUBLISH', 15, 30, 'Thưởng điểm khi xuất bản hướng dẫn từng bước (Workflow) cho cộng đồng.'),
        ('CONTENT_VIOLATION_PENALTY', 'Vi phạm quy tắc cộng đồng', 'GOVERNANCE_PENALTY', -20, NULL, 'Trừ điểm uy tín khi nội dung bị gỡ bỏ do vi phạm tiêu chuẩn cộng đồng FHub.')
)
INSERT INTO "Interaction"."ReputationRules" (
    "RuleCode", "RuleName", "EventType", "PointsDelta", "DailyLimit", "Description",
    "IsActive", "CreatedByStaffId", "UpdatedByStaffId", "CreatedAt", "UpdatedAt"
)
SELECT
    rr."RuleCode",
    rr."RuleName",
    rr."EventType",
    rr."PointsDelta",
    rr."DailyLimit",
    rr."Description",
    TRUE,
    (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
    (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
FROM raw_rules rr
ON CONFLICT ("RuleCode") DO UPDATE
SET "RuleName" = EXCLUDED."RuleName",
    "EventType" = EXCLUDED."EventType",
    "PointsDelta" = EXCLUDED."PointsDelta",
    "DailyLimit" = EXCLUDED."DailyLimit",
    "Description" = EXCLUDED."Description",
    "IsActive" = TRUE,
    "UpdatedByStaffId" = EXCLUDED."UpdatedByStaffId",
    "UpdatedAt" = CURRENT_TIMESTAMP;

-- ============================================================================
-- 13. [NHÓM 1] SEED INTERACTION.BADGES (System Gamification Master Data)
-- ============================================================================
WITH raw_badges ("BadgeCode", "BadgeName", "Description", "IconUrl", "CriteriaType", "CriteriaValue") AS (
    VALUES
        ('FIRST_STEP', 'Tân binh FHub', 'Hoàn thành đóng góp nội dung đầu tiên trên nền tảng học thuật FHub.', '/assets/badges/first-step.svg', 'TOTAL_CONTRIBUTIONS', 1),
        ('CURIOUS_MIND', 'Tinh thần Học hỏi', 'Đặt 5 câu hỏi học thuật nhận được phản hồi tích cực từ cộng đồng.', '/assets/badges/curious-mind.svg', 'QUESTIONS_COUNT', 5),
        ('PROBLEM_SOLVER', 'Người Giải quyết Vấn đề', 'Có câu trả lời đầu tiên được chọn làm Best Answer.', '/assets/badges/problem-solver.svg', 'ACCEPTED_ANSWERS', 1),
        ('HELPFUL_MENTOR', 'Tiền bối Nhiệt huyết', 'Có 10 câu trả lời được chọn làm Best Answer giúp đỡ sinh viên khóa dưới.', '/assets/badges/helpful-mentor.svg', 'ACCEPTED_ANSWERS', 10),
        ('VERIFIED_SCHOLAR', 'Học giả Chuẩn xác', 'Có 5 câu trả lời được Kiểm duyệt viên (Moderator) xác thực chuyên môn.', '/assets/badges/verified-scholar.svg', 'VERIFIED_ANSWERS', 5),
        ('STUDY_SHARER', 'Kho tàng Tài liệu', 'Chia sẻ 5 tài liệu học tập (Study Materials) hữu ích cho cộng đồng.', '/assets/badges/study-sharer.svg', 'MATERIALS_UPLOADED', 5),
        ('REVIEW_EXPERT', 'Chuyên gia Review Môn', 'Đóng góp 5 bài đánh giá môn học và bí kíp qua môn (Survival Tips) chất lượng.', '/assets/badges/review-expert.svg', 'COURSE_REVIEWS_COUNT', 5),
        ('WORKFLOW_ARCHITECT', 'Kiến trúc sư Lộ trình', 'Xây dựng và xuất bản 3 lộ trình hướng dẫn (Workflows) cho sinh viên.', '/assets/badges/workflow-architect.svg', 'WORKFLOWS_PUBLISHED', 3),
        ('RISING_STAR_100', 'Thành viên Uy tín', 'Đạt cột mốc 100 điểm uy tín (Reputation Score) trên FHub.', '/assets/badges/rising-star-100.svg', 'REPUTATION_SCORE', 100),
        ('FPTU_LEGEND_500', 'Ngôi sao Học thuật FPTU', 'Đạt cột mốc 500 điểm uy tín (Reputation Score) và đóng góp xuất sắc cho cộng đồng.', '/assets/badges/fptu-legend-500.svg', 'REPUTATION_SCORE', 500)
)
INSERT INTO "Interaction"."Badges" (
    "BadgeCode", "BadgeName", "Description", "IconUrl", "CriteriaType", "CriteriaValue",
    "IsActive", "CreatedByStaffId", "UpdatedByStaffId", "CreatedAt", "UpdatedAt"
)
SELECT
    rb."BadgeCode",
    rb."BadgeName",
    rb."Description",
    rb."IconUrl",
    rb."CriteriaType",
    rb."CriteriaValue",
    TRUE,
    (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
    (SELECT "StaffId" FROM "Identity"."Staff" WHERE "NormalizedEmail" = 'ADMIN@FHUB.COM.VN'),
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
FROM raw_badges rb
ON CONFLICT ("BadgeCode") DO UPDATE
SET "BadgeName" = EXCLUDED."BadgeName",
    "Description" = EXCLUDED."Description",
    "IconUrl" = EXCLUDED."IconUrl",
    "CriteriaType" = EXCLUDED."CriteriaType",
    "CriteriaValue" = EXCLUDED."CriteriaValue",
    "IsActive" = TRUE,
    "UpdatedByStaffId" = EXCLUDED."UpdatedByStaffId",
    "UpdatedAt" = CURRENT_TIMESTAMP;

-- ============================================================================
-- 14. [NHÓM 1] SEED TAXONOMY.SEMANTICTAGS (Standard FPTU Academic Tags)
--     Required by CourseTags, ContentTags & MutedTags
-- ============================================================================
WITH raw_tags ("TagName", "NormalizedName", "Description") AS (
    VALUES
        -- Nhóm kỳ thi & đánh giá tại ĐH FPT
        ('Practical Exam (PE)', 'practical-exam-pe', 'Đề thi, kinh nghiệm và bài giải thi thực hành (PE) tại Đại học FPT.'),
        ('Final Exam (FE)', 'final-exam-fe', 'Tài liệu ôn tập và câu hỏi trắc nghiệm/tự luận kỳ thi cuối kỳ (FE).'),
        ('Progress Test (PT)', 'progress-test-pt', 'Tài liệu ôn tập các bài kiểm tra định kỳ (Progress Test).'),
        ('Assignment & Project', 'assignment-project', 'Hướng dẫn làm bài tập lớn (Assignment) và đồ án môn học.'),
        ('Lab & Thực hành', 'lab-practice', 'Hướng dẫn giải bài tập thực hành Lab trên lớp.'),
        ('Syllabus & Đề cương', 'syllabus-material', 'Đề cương môn học, tiêu chí chấm điểm và tài liệu gốc trên FLM.'),
        ('Survival Tips (Bí kíp qua môn)', 'survival-tips', 'Kinh nghiệm học tập, lưu ý quan trọng để đạt điểm cao và tránh học lại.'),

        -- Nhóm giai đoạn & nền tảng đặc thù của FPTU
        ('Little UK (LUK)', 'little-uk-luk', 'Chương trình tiếng Anh nền tảng Little UK cho tân sinh viên.'),
        ('On the Job Training (OJT)', 'ojt-internship', 'Kinh nghiệm thực tập doanh nghiệp học kỳ 6 (OJT).'),
        ('Capstone Project (Đồ án tốt nghiệp)', 'capstone-graduation', 'Kinh nghiệm làm đồ án / khóa luận tốt nghiệp học kỳ 9 (SEP490, AIP490, GRM491...).'),
        ('Coursera & MOOC', 'coursera-mooc', 'Các học phần học trực tuyến kết hợp trên nền tảng Coursera (mã môn có đuôi c/m).'),
        ('EduNext & Constructivism', 'edunext', 'Thảo luận nhóm theo phương pháp kiến tạo trên nền tảng EduNext.'),
        ('Khởi nghiệp (Entrepreneurship)', 'startup-entrepreneurship', 'Trải nghiệm khởi nghiệp (EXE101, EXE201) và dự án Startup.'),

        -- Nhóm chủ đề chuyên môn & khối ngành
        ('Lập trình & Kỹ thuật phần mềm', 'software-engineering', 'Chủ đề lập trình, kiến trúc phần mềm, Web, Mobile, .NET, Java, React, Spring.'),
        ('Cấu trúc dữ liệu & Giải thuật', 'dsa-algorithms', 'Cấu trúc dữ liệu, giải thuật và tư duy lập trình (PRF192, PRO192, CSD201).'),
        ('Cơ sở dữ liệu & SQL', 'database-sql', 'Thiết kế cơ sở dữ liệu, truy vấn SQL và quản trị hệ thống dữ liệu (DBI202).'),
        ('Trí tuệ nhân tạo & Khoa học dữ liệu', 'ai-data-science', 'Machine Learning, Deep Learning, Computer Vision, NLP và Phân tích dữ liệu.'),
        ('An toàn thông tin & Mạng máy tính', 'cybersecurity-networking', 'Bảo mật hệ thống, mạng máy tính, mật mã học, DevSecOps và Pentest.'),
        ('Vi mạch, Nhúng, IoT & Ô tô số', 'embedded-iot-ic-automotive', 'Hệ thống nhúng, IoT, Robotics, Thiết kế vi mạch bán dẫn và Công nghệ ô tô số.'),
        ('Thiết kế Đồ họa, 3D & UI/UX', 'graphic-design-uiux', 'Thiết kế mỹ thuật số, UI/UX, hoạt hình 2D/3D và dựng hình kỹ thuật số.'),
        ('Kinh doanh, Quản trị & Chuỗi cung ứng', 'business-supply-chain', 'Quản trị doanh nghiệp, Kinh doanh quốc tế, Thương mại điện tử và Logistics (SCM).'),
        ('Digital Marketing & Truyền thông', 'marketing-communication', 'Digital Marketing, SEO, PR, Truyền thông đa phương tiện và Xây dựng thương hiệu.'),
        ('Tài chính, Kế toán & Fintech', 'finance-accounting-fintech', 'Tài chính doanh nghiệp, Ngân hàng số, Kế toán, Phân tích đầu tư và Fintech.'),
        ('Du lịch, Khách sạn & Sự kiện', 'hospitality-tourism-event', 'Quản trị khách sạn, dịch vụ nhà hàng, lữ hành và tổ chức sự kiện.'),
        ('Pháp luật & Luật kinh tế', 'law-legal-studies', 'Pháp luật đại cương, Luật kinh doanh, Luật thương mại quốc tế và Sở hữu trí tuệ.'),
        ('Ngoại ngữ (Anh - Nhật - Hàn - Trung)', 'foreign-languages', 'Học tập và luyện thi chứng chỉ ngoại ngữ IELTS, JLPT, TOPIK, HSK.'),
        ('Toán học & Tư duy logic', 'mathematics-statistics', 'Toán kỹ thuật, Toán rời rạc, Đại số tuyến tính và Xác suất thống kê (MAE101, MAD101, MAS291).'),
        ('Đại cương, Kỹ năng mềm & Thể chất', 'general-education-skills', 'Lý luận chính trị, Vovinam, Nhạc cụ dân tộc và Kỹ năng mềm đại học.')
)
INSERT INTO "Taxonomy"."SemanticTags" (
    "TagName", "NormalizedName", "Description", "CreatedByUserId",
    "IsAiGenerated", "Status", "CreatedAt", "UpdatedAt"
)
SELECT
    rt."TagName",
    rt."NormalizedName",
    rt."Description",
    NULL,
    FALSE,
    'ACTIVE',
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
FROM raw_tags rt
ON CONFLICT ("NormalizedName") DO UPDATE
SET "TagName" = EXCLUDED."TagName",
    "Description" = EXCLUDED."Description",
    "Status" = 'ACTIVE',
    "UpdatedAt" = CURRENT_TIMESTAMP;

-- ============================================================================
-- 15. [NHÓM 1] SEED TAXONOMY.COURSETAGS (Auto-link Courses with SemanticTags)
--     Automatically tags all 1,148 courses so tag filtering works out-of-the-box
-- ============================================================================
INSERT INTO "Taxonomy"."CourseTags" (
    "CourseId", "SemanticTagId", "AssignedByUserId", "AssignmentSource", "AssignedAt"
)
SELECT DISTINCT
    c."CourseId",
    st."SemanticTagId",
    CAST(NULL AS BIGINT) AS "AssignedByUserId",
    'SYSTEM_SEED',
    CURRENT_TIMESTAMP
FROM temp_courses tc
INNER JOIN "Taxonomy"."Course" c ON c."CourseCode" = tc."CourseCode"
INNER JOIN "Taxonomy"."SemanticTags" st ON (
    -- Gắn tag tự động cho các môn học trực tuyến Coursera (mã môn kết thúc bằng c hoặc m)
    (tc."CourseCode" ~ '[cm]$' AND st."NormalizedName" = 'coursera-mooc')
    -- Gắn tag cho Đồ án / Khóa luận tốt nghiệp
    OR ((tc."CourseCode" ~ '49\d|_GRA' OR COALESCE(tc."CreditCount", 0) = 10) AND st."NormalizedName" = 'capstone-graduation')
    -- Gắn tag cho Thực tập OJT
    OR (tc."CourseCode" = 'OJT' AND st."NormalizedName" = 'ojt-internship')
    -- Gắn tag cho Tiếng Anh Little UK
    OR (tc."CourseCode" ~ '^LUK' AND st."NormalizedName" = 'little-uk-luk')
    -- Gắn tag cho Khởi nghiệp
    OR (tc."CourseCode" ~ '^(EXE|SYB|ETR)' AND st."NormalizedName" = 'startup-entrepreneurship')
    -- Gắn tag cho Toán & Xác suất thống kê
    OR (tc."CourseCode" ~ '^(MAE|MAD|MAS|MAC|MAA|MAI|MAN)' AND st."NormalizedName" = 'mathematics-statistics')
    -- Gắn tag cho Cấu trúc dữ liệu & Lập trình nền tảng
    OR (tc."CourseCode" ~ '^(PRF|PRO192|CSD|PFP)' AND st."NormalizedName" = 'dsa-algorithms')
    -- Gắn tag cho Cơ sở dữ liệu
    OR (tc."CourseCode" ~ '^(DBI|DBS|EDB)' AND st."NormalizedName" = 'database-sql')
    -- Gắn tag theo chuyên ngành (MajorCode)
    OR (tc."MajorCode" IN ('SE', 'IT', 'IS') AND st."NormalizedName" = 'software-engineering')
    OR (tc."MajorCode" IN ('AI', 'DS', 'CS-AI', 'BA-DA') AND st."NormalizedName" = 'ai-data-science')
    OR (tc."MajorCode" IN ('IA', 'CS-SEC') AND st."NormalizedName" = 'cybersecurity-networking')
    OR (tc."MajorCode" IN ('IC', 'AS', 'RA') AND st."NormalizedName" = 'embedded-iot-ic-automotive')
    OR (tc."MajorCode" = 'GD' AND st."NormalizedName" = 'graphic-design-uiux')
    OR (tc."MajorCode" IN ('BBA', 'IB', 'EC', 'SCM', 'PM') AND st."NormalizedName" = 'business-supply-chain')
    OR (tc."MajorCode" IN ('DM', 'MMC', 'PR', 'IMC', 'BC', 'CXM') AND st."NormalizedName" = 'marketing-communication')
    OR (tc."MajorCode" IN ('FIN', 'CF', 'SF', 'BF') AND st."NormalizedName" = 'finance-accounting-fintech')
    OR (tc."MajorCode" IN ('HM', 'TM', 'EEM') AND st."NormalizedName" = 'hospitality-tourism-event')
    OR (tc."MajorCode" IN ('EL', 'ITL') AND st."NormalizedName" = 'law-legal-studies')
    OR (tc."FacultyCode" IN ('EN', 'JP', 'KR', 'CN') AND st."NormalizedName" = 'foreign-languages')
    OR (tc."CourseScope" = 'COMMON' AND st."NormalizedName" = 'general-education-skills')
)
ON CONFLICT ("CourseId", "SemanticTagId") DO NOTHING;

DROP TABLE IF EXISTS temp_courses;

COMMIT;

-- ============================================================================
-- 16. VERIFICATION QUERIES (Check All Seeded Data)
-- ============================================================================

-- 16.1. Kiểm tra danh sách tài khoản Staff & Users
SELECT
    'Identity.Staff' AS "Table",
    s."StaffId" AS "Id",
    s."Email",
    r."RoleCode" AS "Role_Or_AcademicStatus",
    s."StaffCode" AS "Code",
    s."TwoFactorEnabled" AS "2FA",
    s."AccountStatus" AS "Status"
FROM "Identity"."Staff" s
INNER JOIN "Identity"."Roles" r ON s."RoleId" = r."RoleId"
UNION ALL
SELECT
    'Identity.Users' AS "Table",
    u."UserId" AS "Id",
    u."Email",
    u."AcademicStatus" AS "Role_Or_AcademicStatus",
    u."StudentCode" AS "Code",
    u."TwoFactorEnabled" AS "2FA",
    u."AccountStatus" AS "Status"
FROM "Identity"."Users" u
ORDER BY "Table", "Id";

-- 16.2. Kiểm tra tổng số bản ghi của toàn bộ các bảng đã Seed
SELECT
    (SELECT COUNT(*) FROM "Taxonomy"."Campuses") AS "Campuses (5)",
    (SELECT COUNT(*) FROM "Taxonomy"."Majors") AS "Majors (9)",
    (SELECT COUNT(*) FROM "Taxonomy"."CampusMajors") AS "CampusMajors (45)",
    (SELECT COUNT(*) FROM "Taxonomy"."Specializations") AS "Specializations (41)",
    (SELECT COUNT(*) FROM "Taxonomy"."Curricula") AS "Curricula (41)",
    (SELECT COUNT(*) FROM "Taxonomy"."Course") AS "Courses (1148)",
    (SELECT COUNT(*) FROM "Taxonomy"."CurriculumCourses") AS "CurriculumCourses",
    (SELECT COUNT(*) FROM "Taxonomy"."SemanticTags") AS "SemanticTags (28)",
    (SELECT COUNT(*) FROM "Taxonomy"."CourseTags") AS "CourseTags",
    (SELECT COUNT(*) FROM "Interaction"."ReputationRules") AS "ReputationRules (14)",
    (SELECT COUNT(*) FROM "Interaction"."Badges") AS "Badges (10)";
