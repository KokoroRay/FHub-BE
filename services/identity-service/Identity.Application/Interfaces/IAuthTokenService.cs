using System.Threading;
using System.Threading.Tasks;
using Identity.Application.DTOs;
using Identity.Domain.Entities;

namespace Identity.Application.Interfaces;

public interface IAuthTokenService
{
    Task<AuthResponseDto> IssueTokensAndRecordSessionAsync(
        User user,
        string? deviceName,
        string? deviceType,
        string? ipAddress,
        string? portal = null,
        CancellationToken cancellationToken = default);
}
