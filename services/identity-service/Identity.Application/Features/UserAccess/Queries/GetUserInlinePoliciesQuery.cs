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

public record GetUserInlinePoliciesQuery(int UserId) : IRequest<List<PolicyDto>>;

public class GetUserInlinePoliciesQueryHandler : IRequestHandler<GetUserInlinePoliciesQuery, List<PolicyDto>>
{
    private readonly IIdentityDbContext _context;

    public GetUserInlinePoliciesQueryHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<List<PolicyDto>> Handle(GetUserInlinePoliciesQuery query, CancellationToken cancellationToken)
    {
        var userExists = await _context.Users.AnyAsync(u => u.UserId == query.UserId, cancellationToken);
        if (!userExists)
        {
            throw new NotFoundException("User", query.UserId);
        }

        var policies = await _context.UserPolicies
            .AsNoTracking()
            .Where(up => up.UserId == query.UserId && up.Policy != null)
            .Select(up => new PolicyDto
            {
                PolicyId = up.Policy!.PolicyId,
                PolicyName = up.Policy.PolicyName,
                Description = up.Policy.Description,
                CreatedAt = up.Policy.CreatedAt,
                UpdatedAt = up.Policy.UpdatedAt,
                AttachedRolesCount = up.Policy.RolePolicies.Count,
                AttachedUsersCount = up.Policy.UserPolicies.Count
            })
            .ToListAsync(cancellationToken);

        return policies;
    }
}
