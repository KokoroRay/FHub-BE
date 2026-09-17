using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Governance.Application.DTOs;
using Governance.Application.DTOs.UserManagement;
using Governance.Application.Interfaces;
using Governance.Application.Interfaces.Clients;

namespace Governance.Application.Features.UserManagement.Queries;

public record GetUserAccountsListQuery(UserFilterQuery Query) : IRequest<PagedResult<UserAccountListDto>>;

public class GetUserAccountsListQueryHandler : IRequestHandler<GetUserAccountsListQuery, PagedResult<UserAccountListDto>>
{
    private readonly IIdentityServiceClient _identityClient;
    private readonly IGovernanceDbContext _context;

    public GetUserAccountsListQueryHandler(
        IIdentityServiceClient identityClient,
        IGovernanceDbContext context)
    {
        _identityClient = identityClient;
        _context = context;
    }

    public async Task<PagedResult<UserAccountListDto>> Handle(GetUserAccountsListQuery request, CancellationToken cancellationToken)
    {
        // 1. Fetch user accounts from Identity Service via REST client
        var usersPaged = await _identityClient.GetUsersAsync(request.Query, cancellationToken);
        if (usersPaged.Items == null || usersPaged.Items.Count == 0)
        {
            return new PagedResult<UserAccountListDto>(new List<UserAccountListDto>(), 0, request.Query.PageNumber, request.Query.PageSize);
        }

        var userIds = usersPaged.Items.Select(u => u.UserId).ToList();

        // 2. Query active sanctions from Governance database for these users
        var now = DateTime.UtcNow;
        var activeSanctions = await _context.UserSanctions
            .Where(s => userIds.Contains(s.UserId) && s.IsActive && (s.EndDate == null || s.EndDate > now))
            .ToListAsync(cancellationToken);

        var activeSanctionsMap = activeSanctions
            .GroupBy(s => s.UserId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.StartDate).First());

        // 3. Map to UserAccountListDto
        var resultItems = usersPaged.Items.Select(u =>
        {
            var hasActiveSanction = activeSanctionsMap.TryGetValue(u.UserId, out var activeSanction);
            var effectiveStatus = u.Status;
            if (hasActiveSanction && activeSanction != null)
            {
                if (activeSanction.SanctionType == "Suspend")
                    effectiveStatus = "Suspended";
                else if (activeSanction.SanctionType == "Mute")
                    effectiveStatus = "Muted";
            }

            return new UserAccountListDto
            {
                UserId = u.UserId,
                Email = u.Email,
                FullName = u.FullName,
                DisplayName = u.FullName,
                Status = effectiveStatus,
                Roles = u.Roles != null && u.Roles.Count > 0 ? u.Roles : (u.RoleName != null ? new List<string> { u.RoleName } : new List<string>()),
                HasActiveSanctions = hasActiveSanction,
                ActiveSanctionType = activeSanction?.SanctionType,
                SanctionEndDate = activeSanction?.EndDate,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt
            };
        }).ToList();

        return new PagedResult<UserAccountListDto>(resultItems, usersPaged.TotalCount, usersPaged.PageNumber, usersPaged.PageSize);
    }
}
