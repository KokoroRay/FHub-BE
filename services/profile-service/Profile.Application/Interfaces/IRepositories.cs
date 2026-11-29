using Profile.Domain.Entities;

namespace Profile.Application.Interfaces;

// Interface truy xuất dữ liệu hồ sơ người dùng (mỗi User có 1 UserProfile liên kết qua UserId)
public interface IUserProfileRepository
{
    // Tìm hồ sơ theo UserId (chưa bị xóa mềm), không tải kèm các collection liên quan
    Task<UserProfile?> GetByUserIdAsync(long userId, CancellationToken ct = default);

    // Tìm hồ sơ theo ProfileId (chưa bị xóa mềm), không tải kèm các collection liên quan
    Task<UserProfile?> GetByProfileIdAsync(long profileId, CancellationToken ct = default);

    // Tìm hồ sơ theo ProfileId và tải kèm ProfileLinks, MutedTags, DataExportRequests
    Task<UserProfile?> GetByProfileIdWithDetailsAsync(long profileId, CancellationToken ct = default);

    // Thêm mới bản ghi UserProfile vào DbContext
    Task AddAsync(UserProfile profile, CancellationToken ct = default);

    // Lưu tất cả thay đổi trong DbContext xuống cơ sở dữ liệu
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

// Interface quản lý danh sách tag bị chặn (MutedTag) trên feed của người dùng
public interface IMutedTagRepository
{
    // Tìm bản ghi MutedTag theo cặp (ProfileId, SemanticTagId) để kiểm tra trùng lặp hoặc xóa
    Task<MutedTag?> GetAsync(long profileId, long semanticTagId, CancellationToken ct = default);

    // Lấy toàn bộ danh sách tag đã bị chặn của một hồ sơ
    Task<List<MutedTag>> GetByProfileIdAsync(long profileId, CancellationToken ct = default);

    // Thêm MutedTag mới vào DbContext
    Task AddAsync(MutedTag mutedTag, CancellationToken ct = default);

    // Đánh dấu xóa MutedTag khỏi DbContext
    void Remove(MutedTag mutedTag);

    // Lưu thay đổi xuống cơ sở dữ liệu
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

// Interface quản lý danh sách liên kết mạng xã hội (ProfileLink) của hồ sơ
public interface IProfileLinkRepository
{
    // Lấy tất cả liên kết của một hồ sơ, sắp xếp theo DisplayOrder
    Task<List<ProfileLink>> GetByProfileIdAsync(long profileId, CancellationToken ct = default);

    // Tìm liên kết theo ProfileLinkId
    Task<ProfileLink?> GetByIdAsync(long profileLinkId, CancellationToken ct = default);

    // Tìm liên kết theo ProfileId và tên nền tảng (ví dụ: GitHub, LinkedIn)
    Task<ProfileLink?> GetByProfileAndPlatformAsync(long profileId, string platformName, CancellationToken ct = default);

    // Thêm một liên kết mới vào DbContext
    Task AddAsync(ProfileLink link, CancellationToken ct = default);

    // Xóa hàng loạt liên kết khỏi DbContext (dùng khi đồng bộ lại toàn bộ links)
    void RemoveRange(IEnumerable<ProfileLink> links);

    // Lưu thay đổi xuống cơ sở dữ liệu
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

// Interface quản lý yêu cầu xuất dữ liệu cá nhân (DataExportRequest - GDPR Takeout)
public interface IDataExportRequestRepository
{
    // Tìm yêu cầu xuất dữ liệu đang ở trạng thái PENDING của một hồ sơ để tránh trùng lặp
    Task<DataExportRequest?> GetPendingByProfileIdAsync(long profileId, CancellationToken ct = default);

    // Thêm mới yêu cầu xuất dữ liệu vào DbContext
    Task AddAsync(DataExportRequest request, CancellationToken ct = default);

    // Lưu thay đổi xuống cơ sở dữ liệu
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
