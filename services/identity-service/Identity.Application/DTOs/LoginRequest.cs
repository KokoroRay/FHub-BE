namespace Identity.Application.DTOs;

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? Portal { get; set; } // "admin", "staff", "main", "student" or domain like "admin.fhub.edu.vn"
    public string? ClientDomain { get; set; }
    public string? DeviceName { get; set; }
    public string? DeviceType { get; set; }
    public string? IpAddress { get; set; }
}
