using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Roles.Queries;

public record GetRoleByIdQuery(int RoleId) : IRequest<RoleDetailDto>;

public class GetRoleByIdQueryHandler : IRequestHandler<GetRoleByIdQuery, RoleDetailDto>
{
    private readonly IIdentityDbContext _context;

    public GetRoleByIdQueryHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<RoleDetailDto> Handle(GetRoleByIdQuery query, CancellationToken cancellationToken)
    {
        var role = await _context.Roles
            .AsNoTracking()
            .Include(r => r.RolePolicies)
                .ThenInclude(rp => rp.Policy)
            .Include(r => r.UserRoles)
            .FirstOrDefaultAsync(r => r.RoleId == query.RoleId, cancellationToken);

        if (role == null)
        {
            throw new NotFoundException("Role", query.RoleId);
        }

        var totalUsers = role.UserRoles.Select(ur => ur.UserId).Distinct().Count();

        return new RoleDetailDto
        {
            RoleId = role.RoleId,
            RoleName = role.RoleName,
            Description = role.Description,
            PoliciesCount = role.RolePolicies.Count,
            UsersCount = totalUsers,
            Policies = role.RolePolicies
                .Where(rp => rp.Policy != null)
                .Select(rp => new PolicyDto
                {
                    PolicyId = rp.Policy!.PolicyId,
                    PolicyName = rp.Policy.PolicyName,
                    Description = rp.Policy.Description,
                    AttachedRolesCount = rp.Policy.RolePolicies.Count,
                    AttachedUsersCount = rp.Policy.UserPolicies.Count
                })
                .ToList()
        };
    }
}
