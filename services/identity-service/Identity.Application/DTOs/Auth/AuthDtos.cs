namespace Identity.Application.DTOs.Auth;

public record UserInfoDto
{
    public long UserId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string? StudentCode { get; init; }
    public string? FullName { get; init; }
    public string? Role { get; init; }
    public IReadOnlyList<string> Roles { get; init; } = [];
    public string AccountStatus { get; init; } = string.Empty;
    public bool EmailVerified { get; init; }
    public string? AvatarUrl { get; init; }
    public string? VerificationStatus { get; init; }
    public bool IsStaff { get; init; }
    public DateTime? CreatedAt { get; init; }
}

public record LoginResponseDto
{
    public bool RequiresTwoFactor { get; init; }
    public string? TwoFactorToken { get; init; }
    public string? TwoFactorMethod { get; init; }
    public string? AccessToken { get; init; }
    public string? RefreshToken { get; init; }
    public int? ExpiresInSeconds { get; init; }
    public long? SessionId { get; init; }
    public UserInfoDto? User { get; init; }
}

public record UserDeviceDto
{
    public long DeviceId { get; init; }
    public string DeviceFingerprint { get; init; } = string.Empty;
    public string? DeviceName { get; init; }
    public string? DeviceType { get; init; }
    public string? OperatingSystem { get; init; }
    public string? Browser { get; init; }
    public bool IsTrusted { get; init; }
    public DateTime FirstSeenAt { get; init; }
    public DateTime LastSeenAt { get; init; }
    public bool IsRevoked { get; init; }
}

public record UserSessionDto
{
    public long SessionId { get; init; }
    public long? UserId { get; init; }
    public long? StaffId { get; init; }
    public long? DeviceId { get; init; }
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime LastActiveAt { get; init; }
    public DateTime RefreshTokenExpiresAt { get; init; }
    public bool IsActive { get; init; }
    public bool IsCurrentSession { get; init; }
    public DateTime? RevokedAt { get; init; }
    public string? RevokeReason { get; init; }
    public UserDeviceDto? Device { get; init; }
}

public record ActiveSessionsAndDevicesResponseDto
{
    public IReadOnlyList<UserSessionDto> Sessions { get; init; } = [];
    public IReadOnlyList<UserDeviceDto> Devices { get; init; } = [];
    public int TotalActiveSessions { get; init; }
    public int TotalDevices { get; init; }
}

public record PasswordRecoveryResponseDto
{
    public string Email { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    /// <summary>
    /// Included in development/test environments for convenient verification.
    /// </summary>
    public string? DevResetToken { get; init; }
}

public record RegisterOtpResponseDto
{
    public string Email { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    /// <summary>
    /// Included in development/test environments for convenient verification.
    /// </summary>
    public string? DevOtp { get; init; }
}
