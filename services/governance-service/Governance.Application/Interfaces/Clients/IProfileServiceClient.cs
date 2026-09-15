using System.Threading;
using System.Threading.Tasks;
using Governance.Application.DTOs.External;

namespace Governance.Application.Interfaces.Clients;

public interface IProfileServiceClient
{
    Task<UserProfileDto?> GetProfileByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<bool> WipeUserProfileAsync(int userId, CancellationToken cancellationToken = default);
    Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default);
}
