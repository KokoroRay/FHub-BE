using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Roles.Commands;

public record UpdateRoleCommand(int RoleId, UpdateRoleRequest Request) : IRequest<RoleDto>;

public class UpdateRoleCommandHandler : IRequestHandler<UpdateRoleCommand, RoleDto>
{
    private readonly IIdentityDbContext _context;

    public UpdateRoleCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<RoleDto> Handle(UpdateRoleCommand command, CancellationToken cancellationToken)
    {
        var role = await _context.Roles
            .Include(r => r.RolePolicies)
            .Include(r => r.UserRoles)
            .FirstOrDefaultAsync(r => r.RoleId == command.RoleId, cancellationToken);

        if (role == null)
        {
            throw new NotFoundException("Role", command.RoleId);
        }

        var newName = command.Request.RoleName.Trim();

        var systemRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Admin", "Staff", "Student", "Role_Admin", "Role_Staff", "Role_Student" };
        if (systemRoles.Contains(role.RoleName) && !role.RoleName.Equals(newName, StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException($"System role '{role.RoleName}' cannot be renamed.");
        }

        // Duplicate name check
        var duplicateExists = await _context.Roles
            .AnyAsync(r => r.RoleId != command.RoleId && r.RoleName.ToLower() == newName.ToLower(), cancellationToken);

        if (duplicateExists)
        {
            throw new ConflictException($"Another role with name '{newName}' already exists.");
        }

        role.RoleName = newName;
        role.Description = command.Request.Description?.Trim();

        await _context.SaveChangesAsync(cancellationToken);

        var totalUsers = role.UserRoles.Select(ur => ur.UserId).Distinct().Count();

        return new RoleDto
        {
            RoleId = role.RoleId,
            RoleName = role.RoleName,
            Description = role.Description,
            PoliciesCount = role.RolePolicies.Count,
            UsersCount = totalUsers
        };
    }
}
