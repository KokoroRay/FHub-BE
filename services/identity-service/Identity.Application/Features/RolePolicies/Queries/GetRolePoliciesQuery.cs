using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.RolePolicies.Queries;

public record GetRolePoliciesQuery(int RoleId) : IRequest<List<PolicyDto>>;

public class GetRolePoliciesQueryHandler : IRequestHandler<GetRolePoliciesQuery, List<PolicyDto>>
{
    private readonly IIdentityDbContext _context;

    public GetRolePoliciesQueryHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<List<PolicyDto>> Handle(GetRolePoliciesQuery query, CancellationToken cancellationToken)
    {
        var roleExists = await _context.Roles.AnyAsync(r => r.RoleId == query.RoleId, cancellationToken);
        if (!roleExists)
        {
            throw new NotFoundException("Role", query.RoleId);
        }

        var policies = await _context.RolePolicies
            .AsNoTracking()
            .Where(rp => rp.RoleId == query.RoleId && rp.Policy != null)
            .Select(rp => new PolicyDto
            {
                PolicyId = rp.Policy!.PolicyId,
                PolicyName = rp.Policy.PolicyName,
                Description = rp.Policy.Description,
                CreatedAt = rp.Policy.CreatedAt,
                UpdatedAt = rp.Policy.UpdatedAt,
                AttachedRolesCount = rp.Policy.RolePolicies.Count,
                AttachedUsersCount = rp.Policy.UserPolicies.Count
            })
            .ToListAsync(cancellationToken);

        return policies;
    }
}
