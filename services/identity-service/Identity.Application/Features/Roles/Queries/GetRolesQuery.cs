using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;

namespace Identity.Application.Features.Roles.Queries;

public record GetRolesQuery(RoleFilterQuery Filter) : IRequest<PagedResult<RoleDto>>;

public class GetRolesQueryHandler : IRequestHandler<GetRolesQuery, PagedResult<RoleDto>>
{
    private readonly IIdentityDbContext _context;

    public GetRolesQueryHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<RoleDto>> Handle(GetRolesQuery query, CancellationToken cancellationToken)
    {
        var filter = query.Filter;
        var q = _context.Roles.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var kw = filter.Keyword.Trim().ToLower();
            q = q.Where(r => r.RoleName.ToLower().Contains(kw) || (r.Description != null && r.Description.ToLower().Contains(kw)));
        }

        var totalCount = await q.CountAsync(cancellationToken);

        var pageNumber = filter.PageNumber < 1 ? 1 : filter.PageNumber;
        var pageSize = filter.PageSize < 1 ? 20 : (filter.PageSize > 100 ? 100 : filter.PageSize);

        var items = await q
            .OrderBy(r => r.RoleId)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RoleDto
            {
                RoleId = r.RoleId,
                RoleName = r.RoleName,
                Description = r.Description,
                IsSystemRole = r.IsSystemRole,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt,
                PoliciesCount = r.RolePolicies.Count,
                UsersCount = r.UserRoles.Count + r.Users.Count(u => !r.UserRoles.Any(ur => ur.UserId == u.UserId))
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<RoleDto>(items, totalCount, pageNumber, pageSize);
    }
}
