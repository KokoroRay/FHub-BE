using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.UserAccess.Commands;

public record AttachRoleToUserCommand(int UserId, AttachRoleToUserRequest Request) : IRequest<UserRoleDto>;

public class AttachRoleToUserCommandHandler : IRequestHandler<AttachRoleToUserCommand, UserRoleDto>
{
    private readonly IIdentityDbContext _context;

    public AttachRoleToUserCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<UserRoleDto> Handle(AttachRoleToUserCommand command, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == command.UserId, cancellationToken);
        if (user == null)
        {
            throw new NotFoundException("User", command.UserId);
        }

        var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleId == command.Request.RoleId, cancellationToken);
        if (role == null)
        {
            throw new NotFoundException("Role", command.Request.RoleId);
        }

        var existingUserRole = await _context.UserRoles
            .FirstOrDefaultAsync(ur => ur.UserId == command.UserId && ur.RoleId == command.Request.RoleId, cancellationToken);

        if (existingUserRole != null)
        {
            return new UserRoleDto
            {
                UserRoleId = existingUserRole.UserRoleId,
                UserId = user.UserId,
                UserEmail = user.Email,
                UserFullName = user.FullName,
                RoleId = role.RoleId,
                RoleName = role.RoleName,
                RoleDescription = role.Description,
                AssignedAt = existingUserRole.AssignedAt
            };
        }

        var userRole = new UserRole
        {
            UserId = user.UserId,
            RoleId = role.RoleId,
            AssignedAt = DateTime.UtcNow
        };

        // If user's primary RoleId is empty/default or not set, sync primary RoleId
        if (user.RoleId == 0)
        {
            user.RoleId = role.RoleId;
        }

        await _context.UserRoles.AddAsync(userRole, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new UserRoleDto
        {
            UserRoleId = userRole.UserRoleId,
            UserId = user.UserId,
            UserEmail = user.Email,
            UserFullName = user.FullName,
            RoleId = role.RoleId,
            RoleName = role.RoleName,
            RoleDescription = role.Description,
            AssignedAt = userRole.AssignedAt
        };
    }
}
