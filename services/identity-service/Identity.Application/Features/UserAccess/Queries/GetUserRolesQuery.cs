using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.UserAccess.Queries;

public record GetUserRolesQuery(int UserId) : IRequest<List<RoleDto>>;

public class GetUserRolesQueryHandler : IRequestHandler<GetUserRolesQuery, List<RoleDto>>
{
    private readonly IIdentityDbContext _context;

    public GetUserRolesQueryHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<List<RoleDto>> Handle(GetUserRolesQuery query, CancellationToken cancellationToken)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.UserId == query.UserId, cancellationToken);

        if (user == null)
        {
            throw new NotFoundException("User", query.UserId);
        }

        var rolesMap = new Dictionary<int, RoleDto>();

        // Add primary role if exists
        if (user.Role != null)
        {
            rolesMap[user.Role.RoleId] = new RoleDto
            {
                RoleId = user.Role.RoleId,
                RoleName = user.Role.RoleName,
                Description = user.Role.Description,
                IsSystemRole = user.Role.IsSystemRole,
                CreatedAt = user.Role.CreatedAt,
                UpdatedAt = user.Role.UpdatedAt
            };
        }

        // Add userRoles
        foreach (var ur in user.UserRoles)
        {
            if (ur.Role != null && !rolesMap.ContainsKey(ur.Role.RoleId))
            {
                rolesMap[ur.Role.RoleId] = new RoleDto
                {
                    RoleId = ur.Role.RoleId,
                    RoleName = ur.Role.RoleName,
                    Description = ur.Role.Description,
                    IsSystemRole = ur.Role.IsSystemRole,
                    CreatedAt = ur.Role.CreatedAt,
                    UpdatedAt = ur.Role.UpdatedAt
                };
            }
        }

        return rolesMap.Values.ToList();
    }
}
