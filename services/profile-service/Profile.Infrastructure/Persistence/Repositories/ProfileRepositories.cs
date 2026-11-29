using Microsoft.EntityFrameworkCore;
using Profile.Application.Interfaces;
using Profile.Domain.Entities;
using Profile.Infrastructure.Persistence.Context;

namespace Profile.Infrastructure.Persistence.Repositories;

// Repository triển khai EF Core cho bảng UserProfiles (tự động lọc bỏ bản ghi đã xóa mềm)
public sealed class UserProfileRepository : IUserProfileRepository
{
    private readonly ProfileDbContext _context;
    public UserProfileRepository(ProfileDbContext context) => _context = context;

    // Tìm hồ sơ đang hoạt động theo UserId
    public async Task<UserProfile?> GetByUserIdAsync(long userId, CancellationToken ct = default)
        => await _context.UserProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId && p.DeletedAt == null, ct);

    // Tìm hồ sơ đang hoạt động theo ProfileId
    public async Task<UserProfile?> GetByProfileIdAsync(long profileId, CancellationToken ct = default)
        => await _context.UserProfiles
            .FirstOrDefaultAsync(p => p.ProfileId == profileId && p.DeletedAt == null, ct);

    // Tìm hồ sơ theo ProfileId và tải kèm ProfileLinks, MutedTags, DataExportRequests
    public async Task<UserProfile?> GetByProfileIdWithDetailsAsync(long profileId, CancellationToken ct = default)
        => await _context.UserProfiles
            .Include(p => p.ProfileLinks)
            .Include(p => p.MutedTags)
            .Include(p => p.DataExportRequests)
            .FirstOrDefaultAsync(p => p.ProfileId == profileId && p.DeletedAt == null, ct);

    // Thêm bản ghi UserProfile mới vào DbContext
    public async Task AddAsync(UserProfile profile, CancellationToken ct = default)
        => await _context.UserProfiles.AddAsync(profile, ct);

    // Lưu các thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}

// Repository triển khai EF Core cho bảng MutedTags
public sealed class MutedTagRepository : IMutedTagRepository
{
    private readonly ProfileDbContext _context;
    public MutedTagRepository(ProfileDbContext context) => _context = context;

    // Tìm bản ghi MutedTag theo cặp (ProfileId, SemanticTagId)
    public async Task<MutedTag?> GetAsync(long profileId, long semanticTagId, CancellationToken ct = default)
        => await _context.MutedTags
            .FirstOrDefaultAsync(t => t.ProfileId == profileId && t.SemanticTagId == semanticTagId, ct);

    // Lấy toàn bộ danh sách tag bị chặn của một hồ sơ
    public async Task<List<MutedTag>> GetByProfileIdAsync(long profileId, CancellationToken ct = default)
        => await _context.MutedTags
            .Where(t => t.ProfileId == profileId)
            .ToListAsync(ct);

    // Thêm bản ghi MutedTag mới vào DbContext
    public async Task AddAsync(MutedTag mutedTag, CancellationToken ct = default)
        => await _context.MutedTags.AddAsync(mutedTag, ct);

    // Đánh dấu xóa MutedTag khỏi DbContext
    public void Remove(MutedTag mutedTag)
        => _context.MutedTags.Remove(mutedTag);

    // Lưu các thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}

// Repository triển khai EF Core cho bảng ProfileLinks
public sealed class ProfileLinkRepository : IProfileLinkRepository
{
    private readonly ProfileDbContext _context;
    public ProfileLinkRepository(ProfileDbContext context) => _context = context;

    // Lấy danh sách liên kết của một hồ sơ theo thứ tự DisplayOrder tăng dần
    public async Task<List<ProfileLink>> GetByProfileIdAsync(long profileId, CancellationToken ct = default)
        => await _context.ProfileLinks
            .Where(l => l.ProfileId == profileId)
            .OrderBy(l => l.DisplayOrder)
            .ToListAsync(ct);

    // Tìm một liên kết theo khóa chính ProfileLinkId
    public async Task<ProfileLink?> GetByIdAsync(long profileLinkId, CancellationToken ct = default)
        => await _context.ProfileLinks.FindAsync([profileLinkId], ct);

    // Tìm liên kết theo ProfileId và tên nền tảng
    public async Task<ProfileLink?> GetByProfileAndPlatformAsync(long profileId, string platformName, CancellationToken ct = default)
        => await _context.ProfileLinks
            .FirstOrDefaultAsync(l => l.ProfileId == profileId
                && l.PlatformName == platformName, ct);

    // Thêm liên kết mới vào DbContext
    public async Task AddAsync(ProfileLink link, CancellationToken ct = default)
        => await _context.ProfileLinks.AddAsync(link, ct);

    // Xóa hàng loạt liên kết khỏi DbContext
    public void RemoveRange(IEnumerable<ProfileLink> links)
        => _context.ProfileLinks.RemoveRange(links);

    // Lưu các thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}

// Repository triển khai EF Core cho bảng DataExportRequests
public sealed class DataExportRequestRepository : IDataExportRequestRepository
{
    private readonly ProfileDbContext _context;
    public DataExportRequestRepository(ProfileDbContext context) => _context = context;

    // Tìm yêu cầu xuất dữ liệu đang ở trạng thái PENDING của một hồ sơ
    public async Task<DataExportRequest?> GetPendingByProfileIdAsync(long profileId, CancellationToken ct = default)
        => await _context.DataExportRequests
            .FirstOrDefaultAsync(r => r.ProfileId == profileId && r.Status == "PENDING", ct);

    // Thêm yêu cầu xuất dữ liệu mới vào DbContext
    public async Task AddAsync(DataExportRequest request, CancellationToken ct = default)
        => await _context.DataExportRequests.AddAsync(request, ct);

    // Lưu các thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}
