using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;

namespace Identity.Application.Features.Policies.Queries;

public record GetPoliciesQuery(PolicyFilterQuery Filter) : IRequest<PagedResult<PolicyDto>>;

public class GetPoliciesQueryHandler : IRequestHandler<GetPoliciesQuery, PagedResult<PolicyDto>>
{
    private readonly IIdentityDbContext _context;

    public GetPoliciesQueryHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<PolicyDto>> Handle(GetPoliciesQuery query, CancellationToken cancellationToken)
    {
        var filter = query.Filter;
        var q = _context.Policies.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var kw = filter.Keyword.Trim().ToLower();
            q = q.Where(p => p.PolicyName.ToLower().Contains(kw) || (p.Description != null && p.Description.ToLower().Contains(kw)));
        }

        var totalCount = await q.CountAsync(cancellationToken);

        var pageNumber = filter.PageNumber < 1 ? 1 : filter.PageNumber;
        var pageSize = filter.PageSize < 1 ? 20 : (filter.PageSize > 100 ? 100 : filter.PageSize);

        var items = await q
            .OrderBy(p => p.PolicyName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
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
            .ToListAsync(cancellationToken);

        return new PagedResult<PolicyDto>(items, totalCount, pageNumber, pageSize);
    }
}
