using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;

namespace Identity.Infrastructure.Security;

public sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly string _key;
    private readonly string? _issuer;
    private readonly string? _audience;
    private readonly int _expireMinutes;

    public int AccessTokenExpirationSeconds => _expireMinutes * 60;

    public JwtTokenGenerator(IConfiguration configuration)
    {
        var jwtSection = configuration.GetSection("Jwt");
        _key = !string.IsNullOrWhiteSpace(configuration["JWT_SECRET_KEY"])
            ? configuration["JWT_SECRET_KEY"]!
            : (!string.IsNullOrWhiteSpace(jwtSection["Key"])
                ? jwtSection["Key"]!
                : throw new InvalidOperationException("Configure JWT_SECRET_KEY in environment or appsettings.json."));
        _issuer = configuration["JWT_ISSUER"] ?? jwtSection["Issuer"] ?? "https://api.fhub.com.vn";
        _audience = configuration["JWT_AUDIENCE"] ?? jwtSection["Audience"] ?? "https://fhub.com.vn";
        var expireStr = configuration["JWT_EXPIRE_MINUTES"] ?? jwtSection["ExpireMinutes"];
        _expireMinutes = int.TryParse(expireStr, out var mins) && mins > 0 ? mins : 60;
    }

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

    public (string Token, string TokenHash) GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        var token = Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        var hash = HashToken(token);
        return (token, hash);
    }

    public string HashToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
