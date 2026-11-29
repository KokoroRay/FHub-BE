using Identity.Application.DTOs.Staff;
using Identity.Application.DTOs.Users;
using Identity.Domain.Entities;

namespace Identity.Application.Interfaces;

// Repository quản lý tài khoản người dùng, vai trò, hồ sơ và trạng thái tài khoản.
public interface IUserRepository
{
    Task<User?> GetByIdAsync(long userId, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<List<string>> GetRolesByUserIdAsync(long userId, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task AssignRoleAsync(long userId, string roleCode, CancellationToken cancellationToken = default);
    Task RevokeRoleAsync(long userId, string roleCode, CancellationToken cancellationToken = default);
    Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default);
    Task EnsureGovernanceAccountAsync(long userId, string roleCode, CancellationToken cancellationToken = default);
    Task EnsureProfileAsync(long userId, string fullName, CancellationToken cancellationToken = default);
    Task<(List<UserSummaryDto> Items, int TotalCount)> GetUsersPagedAsync(
        string? search,
        string? role,
        string? campus,
        string? status,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    // Lấy thông tin chi tiết một người dùng kèm dữ liệu hồ sơ cho màn hình Admin.
    Task<UserDetailDto?> GetUserDetailAsync(long userId, CancellationToken cancellationToken = default);

    // Cập nhật AccountStatus của người dùng, ghi lịch sử thay đổi và thu hồi toàn bộ phiên đang hoạt động khi SUSPENDED hoặc DELETED.
    Task UpdateAccountStatusAsync(
        long userId,
        string newStatus,
        string? reason,
        string changeSource,
        long? adminActorId,
        CancellationToken cancellationToken = default);

    // Xóa mềm tài khoản: đặt AccountStatus = DELETED, DeletedAt = hiện tại, ghi lịch sử và thu hồi toàn bộ phiên đang hoạt động.
    Task SoftDeleteAsync(
        long userId,
        string? reason,
        long? adminActorId,
        CancellationToken cancellationToken = default);

    // Trả về lịch sử thay đổi trạng thái của người dùng, sắp xếp mới nhất trước.
    Task<List<AccountStatusHistoryDto>> GetStatusHistoryAsync(
        long userId,
        CancellationToken cancellationToken = default);

    // Đánh dấu VerificationStatus = VERIFIED sau khi phê duyệt xác minh thủ công.
    Task MarkUserVerifiedAsync(
        long userId,
        string verificationMethod,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

// Repository quản lý tài khoản nhân sự, vai trò và trạng thái tài khoản.
public interface IStaffRepository
{
    Task<Staff?> GetByIdAsync(long staffId, CancellationToken cancellationToken = default);
    Task<Staff?> GetByStaffCodeAsync(string staffCode, CancellationToken cancellationToken = default);
    Task<Staff?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<Staff?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<string?> GetRoleCodeByStaffIdAsync(long staffId, CancellationToken cancellationToken = default);
    Task<Role?> GetRoleByCodeAsync(string roleCode, CancellationToken cancellationToken = default);
    Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default);
    Task<(List<StaffSummaryDto> Items, int TotalCount)> GetStaffPagedAsync(
        string? search,
        string? role,
        string? campus,
        string? status,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<StaffDetailDto?> GetStaffDetailAsync(long staffId, CancellationToken cancellationToken = default);
    Task UpdateAccountStatusAsync(
        long staffId,
        string newStatus,
        string? reason,
        string changeSource,
        long? adminActorId,
        CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(
        long staffId,
        string? reason,
        long? adminActorId,
        CancellationToken cancellationToken = default);
    Task<List<AccountStatusHistoryDto>> GetStatusHistoryAsync(
        long staffId,
        CancellationToken cancellationToken = default);
    Task EnsureGovernanceAccountAsync(long staffId, string roleCode, CancellationToken cancellationToken = default);
    Task AddAsync(Staff staff, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

// Repository quản lý phiên đăng nhập và refresh token của người dùng/nhân sự.
public interface IUserSessionRepository
{
    Task<UserSession?> GetByIdAsync(long sessionId, CancellationToken cancellationToken = default);
    Task<UserSession?> GetByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken = default);
    Task<List<UserSession>> GetActiveSessionsByUserIdAsync(long userId, CancellationToken cancellationToken = default);
    Task<List<UserSession>> GetActiveSessionsByStaffIdAsync(long staffId, CancellationToken cancellationToken = default);
    Task<(List<UserSession> Items, int TotalCount)> GetSessionsPagedAsync(long userId, bool activeOnly, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task AddAsync(UserSession session, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

// Repository quản lý danh sách thiết bị đăng nhập theo dấu vân tay thiết bị.
public interface IUserDeviceRepository
{
    Task<UserDevice?> GetByIdAsync(long deviceId, CancellationToken cancellationToken = default);
    Task<UserDevice?> GetByUserAndFingerprintAsync(long userId, string fingerprint, CancellationToken cancellationToken = default);
    Task<UserDevice?> GetByStaffAndFingerprintAsync(long staffId, string fingerprint, CancellationToken cancellationToken = default);
    Task<List<UserDevice>> GetDevicesByUserIdAsync(long userId, CancellationToken cancellationToken = default);
    Task AddAsync(UserDevice device, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

// Repository quản lý các mã token xác thực ngắn hạn (2FA, đặt lại mật khẩu).
public interface IAuthTokenRepository
{
    Task<AuthToken?> GetByTokenHashAsync(string tokenHash, string tokenType, CancellationToken cancellationToken = default);
    Task<List<AuthToken>> GetActiveTokensByUserIdAsync(long userId, string tokenType, CancellationToken cancellationToken = default);
    Task<List<AuthToken>> GetActiveTokensByStaffIdAsync(long staffId, string tokenType, CancellationToken cancellationToken = default);
    Task AddAsync(AuthToken token, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

// Repository quản lý liên kết đăng nhập bên thứ ba (Google SSO).
public interface IExternalLoginRepository
{
    Task<ExternalLogin?> GetByProviderAndProviderUserIdAsync(string provider, string providerUserId, CancellationToken cancellationToken = default);
    Task<ExternalLogin?> GetByUserIdAndProviderAsync(long userId, string provider, CancellationToken cancellationToken = default);
    Task AddAsync(ExternalLogin externalLogin, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

// Repository ghi nhận nhật ký các lần thử đăng nhập (thành công và thất bại).
public interface ILoginAttemptRepository
{
    Task AddAsync(LoginAttempt attempt, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
