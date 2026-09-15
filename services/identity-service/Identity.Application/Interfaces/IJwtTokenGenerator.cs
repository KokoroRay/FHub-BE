using System.Collections.Generic;
using Identity.Domain.Entities;

namespace Identity.Application.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateAccessToken(User user, string sessionId, IEnumerable<string> roles, IEnumerable<string> permissions);
    string GenerateRefreshToken();
    string GenerateResetToken();
    int GetAccessTokenExpirationMinutes();
    int GetRefreshTokenExpirationDays();
}
