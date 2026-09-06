using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Policies.Queries;

public record GetPolicyByIdQuery(int PolicyId) : IRequest<PolicyDto>;

public class GetPolicyByIdQueryHandler : IRequestHandler<GetPolicyByIdQuery, PolicyDto>
{
    private readonly IIdentityDbContext _context;

    public GetPolicyByIdQueryHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<PolicyDto> Handle(GetPolicyByIdQuery query, CancellationToken cancellationToken)
    {
        var policy = await _context.Policies
            .AsNoTracking()
            .Where(p => p.PolicyId == query.PolicyId)
            .Select(p => new PolicyDto
            {
                PolicyId = p.PolicyId,
                PolicyName = p.PolicyName,
                Description = p.Description,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                AttachedRolesCount = p.RolePolicies.Count,
                AttachedUsersCount = p.UserPolicies.Count
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (policy == null)
        {
            throw new NotFoundException("Policy", query.PolicyId);
        }

        return policy;
    }
}
