using System;

namespace Identity.Application.DTOs;

public class ActiveSessionDto
{
    public int SessionId { get; set; }
    public int UserId { get; set; }
    public string? DeviceName { get; set; }
    public string? DeviceType { get; set; }
    public string? IpAddress { get; set; }
    public DateTime LoginAt { get; set; }
    public DateTime? LastActivityAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsRevoked { get; set; }
    public bool IsCurrentSession { get; set; }
}

public class LogoutRequest
{
    public int? SessionId { get; set; }
    public string? SessionToken { get; set; }
}

public class RevokeSessionResponseDto
{
    public int SessionId { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}
