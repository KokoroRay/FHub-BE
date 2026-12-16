using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;

namespace Identity.Infrastructure.Security;

/*
 * LUỒNG HOẠT ĐỘNG JWT TOKEN - PHÍA SERVER CẤP PHÁT (`identity-service`, TỪ TRÊN XUỐNG DƯỚI):
 * 1. Đọc khóa bí mật `JWT_SECRET_KEY`, `Issuer`, `Audience`, `JWT_EXPIRE_MINUTES` (mặc định 60 phút) từ cấu hình.
 * 2. Khi đăng nhập / refresh thành công:
 *    - `GenerateAccessToken` (User) / `GenerateAccessTokenForStaff` (Staff) đóng gói claims (`sub`, `email`, `sid`, `token_version`, `role`, `is_staff`, `jti`)
 *      và ký bằng thuật toán đối xứng **HMAC-SHA256** tạo thành chuỗi JWT trả về cho Client.
 *    - Đồng thời sinh Refresh Token ngẫu nhiên + băm SHA-256 lưu vào DB (`AuthTokens`) để hỗ trợ cấp lại Access Token khi hết hạn hoặc thu hồi phiên.
 */

// Dịch vụ sinh JWT Access Token (ký HMAC-SHA256), sinh Refresh Token ngẫu nhiên và băm SHA-256 token
public sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly string _key;
    private readonly string? _issuer;
    private readonly string? _audience;
    private readonly int _expireMinutes;

    // Thời hạn sống của Access Token tính bằng giây
    public int AccessTokenExpirationSeconds => _expireMinutes * 60;

    // Đọc khóa bí mật, Issuer, Audience và thời hạn JWT từ biến môi trường hoặc cấu hình appsettings
    public JwtTokenGenerator(IConfiguration configuration)
    {
        var jwtSection = configuration.GetSection("Jwt");
        _key = !string.IsNullOrWhiteSpace(configuration["JWT_SECRET_KEY"])
            ? configuration["JWT_SECRET_KEY"]!
            : (!string.IsNullOrWhiteSpace(jwtSection["Key"])
                ? jwtSection["Key"]!
                : throw new InvalidOperationException("Configure JWT_SECRET_KEY in environment or appsettings.json."));
        if (Encoding.UTF8.GetByteCount(_key) < 64)
            throw new InvalidOperationException("JWT_SECRET_KEY must be at least 64 UTF-8 bytes.");
        _issuer = configuration["JWT_ISSUER"] ?? jwtSection["Issuer"] ?? "https://api.fhub.com.vn";
        _audience = configuration["JWT_AUDIENCE"] ?? jwtSection["Audience"] ?? "https://fhub.com.vn";
        var expireStr = configuration["JWT_EXPIRE_MINUTES"] ?? jwtSection["ExpireMinutes"];
        _expireMinutes = int.TryParse(expireStr, out var mins) && mins > 0 ? mins : 60;
    }

    // Sinh JWT Access Token cho tài khoản người dùng (User) kèm các claim sub, email, sid, token_version và role
    public string GenerateAccessToken(User user, IEnumerable<string> effectiveRoles, long sessionId)
    {
        var claims = new List<Claim>
        {
            new("sub", user.UserId.ToString()),
            new("email", user.Email),
            new("sid", sessionId.ToString()),
            new("token_version", user.TokenVersion.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (!string.IsNullOrWhiteSpace(user.StudentCode))
        {
            claims.Add(new("student_code", user.StudentCode));
        }

        foreach (var role in effectiveRoles)
        {
            if (!string.IsNullOrWhiteSpace(role))
            {
                claims.Add(new("role", role));
            }
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_expireMinutes),
            Issuer = _issuer,
            Audience = _audience,
            SigningCredentials = credentials
        };

        var handler = new JwtSecurityTokenHandler
        {
            SetDefaultTimesOnTokenCreation = false
        };

        var token = handler.CreateToken(tokenDescriptor);
        return handler.WriteToken(token);
    }

    // Sinh JWT Access Token cho tài khoản nhân sự vận hành (Staff) kèm cờ is_staff=true và staff_id
    public string GenerateAccessTokenForStaff(Staff staff, IEnumerable<string> effectiveRoles, long sessionId)
    {
        var claims = new List<Claim>
        {
            new("sub", staff.StaffId.ToString()),
            new("staff_id", staff.StaffId.ToString()),
            new("email", staff.Email),
            new("sid", sessionId.ToString()),
            new("token_version", staff.TokenVersion.ToString()),
            new("is_staff", "true"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (!string.IsNullOrWhiteSpace(staff.StaffCode))
        {
            claims.Add(new("staff_code", staff.StaffCode));
        }

        foreach (var role in effectiveRoles)
        {
            if (!string.IsNullOrWhiteSpace(role))
            {
                claims.Add(new("role", role));
            }
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_expireMinutes),
            Issuer = _issuer,
            Audience = _audience,
            SigningCredentials = credentials
        };

        var handler = new JwtSecurityTokenHandler
        {
            SetDefaultTimesOnTokenCreation = false
        };

        var token = handler.CreateToken(tokenDescriptor);
        return handler.WriteToken(token);
    }

    // Sinh cặp Refresh Token ngẫu nhiên 64 byte dạng Base64Url và mã băm SHA-256 để lưu xuống DB
    public (string Token, string TokenHash) GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        var token = Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        var hash = HashToken(token);
        return (token, hash);
    }

    // Băm token bằng thuật toán SHA-256 trả về chuỗi hex chữ thường
    public string HashToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
