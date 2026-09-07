using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Roles.Commands;

public record DeleteRoleCommand(int RoleId) : IRequest<bool>;

public class DeleteRoleCommandHandler : IRequestHandler<DeleteRoleCommand, bool>
{
    private readonly IIdentityDbContext _context;

    public DeleteRoleCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteRoleCommand command, CancellationToken cancellationToken)
    {
        var role = await _context.Roles
            .Include(r => r.UserRoles)
            .Include(r => r.Users)
            .Include(r => r.RolePolicies)
            .FirstOrDefaultAsync(r => r.RoleId == command.RoleId, cancellationToken);

        if (role == null)
        {
            throw new NotFoundException("Role", command.RoleId);
        }

        if (role.IsSystemRole)
        {
            throw new BadRequestException($"Core system role '{role.RoleName}' cannot be deleted.");
        }

        var assignedUserCount = role.UserRoles.Select(ur => ur.UserId)
            .Union(role.Users.Select(u => u.UserId))
            .Distinct()
            .Count();

        if (assignedUserCount > 0)
        {
            throw new ConflictException(
                $"Cannot delete role '{role.RoleName}' because it is currently assigned to {assignedUserCount} user(s). Please reassign or detach the role from users before deletion.");
        }

        _context.Roles.Remove(role);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
