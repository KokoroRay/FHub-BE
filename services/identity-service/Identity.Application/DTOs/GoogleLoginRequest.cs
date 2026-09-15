namespace Identity.Application.DTOs;

public class GoogleLoginRequest
{
    public string IdToken { get; set; } = string.Empty;
    public string? Portal { get; set; } // "admin", "staff", "main", "student" or domain like "admin.fhub.edu.vn"
    public string? ClientDomain { get; set; }
    public string? DeviceName { get; set; }
    public string? DeviceType { get; set; }
    public string? IpAddress { get; set; }
}
