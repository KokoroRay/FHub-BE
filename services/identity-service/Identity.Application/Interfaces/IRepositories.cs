using Identity.Application.DTOs.Staff;
using Identity.Application.DTOs.Users;
using Identity.Domain.Entities;

namespace Identity.Application.Interfaces;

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

    /// <summary>Gets a single user with enriched profile data for the Admin detail view.</summary>
    Task<UserDetailDto?> GetUserDetailAsync(long userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the AccountStatus of a User, writes an AccountStatusHistory record,
    /// and — when newStatus is SUSPENDED or DELETED — revokes all active sessions.
    /// </summary>
    Task UpdateAccountStatusAsync(
        long userId,
        string newStatus,
        string? reason,
        string changeSource,
        long? adminActorId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft-deletes a User: sets AccountStatus = DELETED, DeletedAt = now,
    /// writes AccountStatusHistory, and revokes all active sessions.
    /// </summary>
    Task SoftDeleteAsync(
        long userId,
        string? reason,
        long? adminActorId,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the status change history for a User, newest first.</summary>
    Task<List<AccountStatusHistoryDto>> GetStatusHistoryAsync(
        long userId,
        CancellationToken cancellationToken = default);

    /// <summary>Marks the user's VerificationStatus = VERIFIED after Manual Verification approval.</summary>
    Task MarkUserVerifiedAsync(
        long userId,
        string verificationMethod,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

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

public interface IUserDeviceRepository
{
    Task<UserDevice?> GetByIdAsync(long deviceId, CancellationToken cancellationToken = default);
    Task<UserDevice?> GetByUserAndFingerprintAsync(long userId, string fingerprint, CancellationToken cancellationToken = default);
    Task<UserDevice?> GetByStaffAndFingerprintAsync(long staffId, string fingerprint, CancellationToken cancellationToken = default);
    Task<List<UserDevice>> GetDevicesByUserIdAsync(long userId, CancellationToken cancellationToken = default);
    Task AddAsync(UserDevice device, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IAuthTokenRepository
{
    Task<AuthToken?> GetByTokenHashAsync(string tokenHash, string tokenType, CancellationToken cancellationToken = default);
    Task<List<AuthToken>> GetActiveTokensByUserIdAsync(long userId, string tokenType, CancellationToken cancellationToken = default);
    Task<List<AuthToken>> GetActiveTokensByStaffIdAsync(long staffId, string tokenType, CancellationToken cancellationToken = default);
    Task AddAsync(AuthToken token, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IExternalLoginRepository
{
    Task<ExternalLogin?> GetByProviderAndProviderUserIdAsync(string provider, string providerUserId, CancellationToken cancellationToken = default);
    Task<ExternalLogin?> GetByUserIdAndProviderAsync(long userId, string provider, CancellationToken cancellationToken = default);
    Task AddAsync(ExternalLogin externalLogin, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ILoginAttemptRepository
{
    Task AddAsync(LoginAttempt attempt, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
