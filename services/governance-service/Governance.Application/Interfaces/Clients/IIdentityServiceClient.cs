using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Governance.Application.DTOs;
using Governance.Application.DTOs.External;
using Governance.Application.DTOs.UserManagement;

namespace Governance.Application.Interfaces.Clients;

public interface IIdentityServiceClient
{
    Task<PagedResult<IdentityUserDto>> GetUsersAsync(UserFilterQuery query, CancellationToken cancellationToken = default);
    Task<IdentityUserDto?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<bool> UpdateUserStatusAsync(int userId, string status, CancellationToken cancellationToken = default);
    Task<bool> AssignRoleAsync(int userId, string roleName, CancellationToken cancellationToken = default);
    Task<bool> WipeUserDataAsync(int userId, string reason, CancellationToken cancellationToken = default);
    Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default);
}
