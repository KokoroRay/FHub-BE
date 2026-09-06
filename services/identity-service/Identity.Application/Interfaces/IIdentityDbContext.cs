using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Identity.Domain.Entities;

namespace Identity.Application.Interfaces;

public interface IIdentityDbContext
{
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<Policy> Policies { get; }
    DbSet<RolePolicy> RolePolicies { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<UserPolicy> UserPolicies { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<PasswordResetToken> PasswordResetTokens { get; }
    DbSet<ActiveSession> ActiveSessions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
