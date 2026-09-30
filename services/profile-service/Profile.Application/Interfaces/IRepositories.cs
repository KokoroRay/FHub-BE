using Profile.Domain.Entities;

// ╔══════════════════════════════════════════════════════════════════════════════╗
// ║  PROFILE SERVICE — REPOSITORY INTERFACES                                    ║
// ║  Tầng: Application Layer                                                    ║
// ║  Mục đích: Định nghĩa "hợp đồng" (Contract/Interface) cho việc truy cập    ║
// ║            Database. Tầng Application chỉ được phép gọi qua interface này, ║
// ║            KHÔNG trực tiếp gọi EF Core hay SQL.                             ║
// ║                                                                              ║
// ║  Luồng phụ thuộc (Dependency Flow):                                         ║
// ║    API Controller                                                            ║
// ║      → MediatR → Handler (Application)                                      ║
// ║        → Interface (Application) [định nghĩa ở đây]                        ║
// ║          → Repository Implementation (Infrastructure) [thực thi EF Core]   ║
// ║                                                                              ║
// ║  Lý do dùng Interface: Dễ Mock (Moq) trong Unit Test, tuân thủ             ║
// ║  nguyên tắc Dependency Inversion (chữ D trong SOLID).                      ║
// ╚══════════════════════════════════════════════════════════════════════════════╝

namespace Profile.Application.Interfaces;

/// <summary>
/// Repository cho UserProfile — đọc/ghi dữ liệu hồ sơ người dùng.
/// Mỗi User có đúng 1 UserProfile, liên kết qua UserId (logical FK, không có physical FK).
/// </summary>
public interface IUserProfileRepository
{
    /// <summary>Tìm profile theo UserId (lấy từ JWT claim). Không bao gồm collections.</summary>
    Task<UserProfile?> GetByUserIdAsync(long userId, CancellationToken ct = default);

    /// <summary>Tìm profile theo ProfileId. Không bao gồm collections.</summary>
    Task<UserProfile?> GetByProfileIdAsync(long profileId, CancellationToken ct = default);

    /// <summary>
    /// Tìm profile theo ProfileId và load kèm tất cả collections (ProfileLinks, MutedTags, DataExportRequests).
    /// Dùng khi cần trả về UserProfileDto đầy đủ thông tin.
    /// </summary>
    Task<UserProfile?> GetByProfileIdWithDetailsAsync(long profileId, CancellationToken ct = default);

    /// <summary>Thêm mới 1 UserProfile vào DbContext (chưa lưu DB, cần gọi SaveChanges).</summary>
    Task AddAsync(UserProfile profile, CancellationToken ct = default);

    /// <summary>Lưu tất cả thay đổi trong DbContext xuống Database.</summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>
/// Repository cho MutedTag — quản lý danh sách tag bị chặn trên feed của user.
/// Khi một tag bị mute, nội dung chứa tag đó sẽ không hiển thị trên feed của người dùng đó.
/// </summary>
public interface IMutedTagRepository
{
    /// <summary>
    /// Tìm 1 MutedTag theo cặp (ProfileId, SemanticTagId).
    /// Dùng để kiểm tra tag đã bị mute chưa trước khi thêm mới.
    /// </summary>
    Task<MutedTag?> GetAsync(long profileId, long semanticTagId, CancellationToken ct = default);

    /// <summary>Lấy toàn bộ danh sách tag đã mute của 1 profile.</summary>
    Task<List<MutedTag>> GetByProfileIdAsync(long profileId, CancellationToken ct = default);

    /// <summary>Thêm MutedTag mới vào DbContext (chưa lưu DB).</summary>
    Task AddAsync(MutedTag mutedTag, CancellationToken ct = default);

    /// <summary>Đánh dấu xóa MutedTag khỏi DbContext (chưa lưu DB).</summary>
    void Remove(MutedTag mutedTag);

    /// <summary>Lưu thay đổi xuống Database.</summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>
/// Repository cho ProfileLink — quản lý danh sách liên kết mạng xã hội của user.
/// Ví dụ: GitHub, LinkedIn, Facebook,...
/// </summary>
public interface IProfileLinkRepository
{
    /// <summary>Lấy tất cả link của 1 profile, sắp xếp theo DisplayOrder.</summary>
    Task<List<ProfileLink>> GetByProfileIdAsync(long profileId, CancellationToken ct = default);

    /// <summary>Tìm 1 link theo ID của nó.</summary>
    Task<ProfileLink?> GetByIdAsync(long profileLinkId, CancellationToken ct = default);

    /// <summary>Tìm link theo Profile và tên nền tảng (ví dụ: "GitHub").</summary>
    Task<ProfileLink?> GetByProfileAndPlatformAsync(long profileId, string platformName, CancellationToken ct = default);

    /// <summary>Thêm 1 link mới vào DbContext (chưa lưu DB).</summary>
    Task AddAsync(ProfileLink link, CancellationToken ct = default);

    /// <summary>
    /// Xóa hàng loạt links khỏi DbContext (chưa lưu DB).
    /// Dùng trong UpdatePersonalInfo để xóa toàn bộ links cũ trước khi thêm mới.
    /// </summary>
    void RemoveRange(IEnumerable<ProfileLink> links);

    /// <summary>Lưu thay đổi xuống Database.</summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>
/// Repository cho DataExportRequest — quản lý yêu cầu xuất dữ liệu cá nhân (GDPR Takeout).
/// Người dùng yêu cầu xuất toàn bộ dữ liệu của mình. Job nền sẽ xử lý và cập nhật URL file.
/// </summary>
public interface IDataExportRequestRepository
{
    /// <summary>
    /// Tìm yêu cầu export đang ở trạng thái PENDING của 1 profile.
    /// Dùng để kiểm tra người dùng đã có yêu cầu chưa xử lý chưa (chặn spam).
    /// </summary>
    Task<DataExportRequest?> GetPendingByProfileIdAsync(long profileId, CancellationToken ct = default);

    /// <summary>Thêm mới DataExportRequest vào DbContext (chưa lưu DB).</summary>
    Task AddAsync(DataExportRequest request, CancellationToken ct = default);

    /// <summary>Lưu thay đổi xuống Database.</summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
