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

public record GetUserEffectivePermissionsQuery(int UserId) : IRequest<UserEffectivePermissionsDto>;

public class GetUserEffectivePermissionsQueryHandler : IRequestHandler<GetUserEffectivePermissionsQuery, UserEffectivePermissionsDto>
{
    private readonly IIdentityDbContext _context;

    public GetUserEffectivePermissionsQueryHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<UserEffectivePermissionsDto> Handle(GetUserEffectivePermissionsQuery query, CancellationToken cancellationToken)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.Role)
                .ThenInclude(r => r!.RolePolicies)
                    .ThenInclude(rp => rp.Policy)
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r!.RolePolicies)
                        .ThenInclude(rp => rp.Policy)
            .Include(u => u.UserPolicies)
                .ThenInclude(up => up.Policy)
            .FirstOrDefaultAsync(u => u.UserId == query.UserId, cancellationToken);

        if (user == null)
        {
            throw new NotFoundException("User", query.UserId);
        }

        var rolesMap = new Dictionary<int, RoleDto>();
        var effectivePoliciesMap = new Dictionary<int, EffectivePolicyDto>();

        // 1. Process primary role
        if (user.Role != null)
        {
            rolesMap[user.Role.RoleId] = new RoleDto
            {
                RoleId = user.Role.RoleId,
                RoleName = user.Role.RoleName,
                Description = user.Role.Description,
                IsSystemRole = user.Role.IsSystemRole,
                CreatedAt = user.Role.CreatedAt,
                UpdatedAt = user.Role.UpdatedAt,
                PoliciesCount = user.Role.RolePolicies.Count
            };

            foreach (var rp in user.Role.RolePolicies.Where(rp => rp.Policy != null))
            {
                effectivePoliciesMap[rp.PolicyId] = new EffectivePolicyDto
                {
                    PolicyId = rp.Policy!.PolicyId,
                    PolicyName = rp.Policy.PolicyName,
                    Description = rp.Policy.Description,
                    SourceType = "Role",
                    SourceRoleName = user.Role.RoleName
                };
            }
        }

        // 2. Process multi-roles from UserRoles
        foreach (var ur in user.UserRoles.Where(ur => ur.Role != null))
        {
            var role = ur.Role!;
            if (!rolesMap.ContainsKey(role.RoleId))
            {
                rolesMap[role.RoleId] = new RoleDto
                {
                    RoleId = role.RoleId,
                    RoleName = role.RoleName,
                    Description = role.Description,
                    IsSystemRole = role.IsSystemRole,
                    CreatedAt = role.CreatedAt,
                    UpdatedAt = role.UpdatedAt,
                    PoliciesCount = role.RolePolicies.Count
                };
            }

            foreach (var rp in role.RolePolicies.Where(rp => rp.Policy != null))
            {
                if (!effectivePoliciesMap.ContainsKey(rp.PolicyId))
                {
                    effectivePoliciesMap[rp.PolicyId] = new EffectivePolicyDto
                    {
                        PolicyId = rp.Policy!.PolicyId,
                        PolicyName = rp.Policy.PolicyName,
                        Description = rp.Policy.Description,
                        SourceType = "Role",
                        SourceRoleName = role.RoleName
                    };
                }
            }
        }

        // 3. Process Inline Policies
        var inlinePoliciesDto = new List<PolicyDto>();
        foreach (var up in user.UserPolicies.Where(up => up.Policy != null))
        {
            var policy = up.Policy!;
            inlinePoliciesDto.Add(new PolicyDto
            {
                PolicyId = policy.PolicyId,
                PolicyName = policy.PolicyName,
                Description = policy.Description,
                CreatedAt = policy.CreatedAt,
                UpdatedAt = policy.UpdatedAt
            });

            // Inline policy can override or complement
            effectivePoliciesMap[policy.PolicyId] = new EffectivePolicyDto
            {
                PolicyId = policy.PolicyId,
                PolicyName = policy.PolicyName,
                Description = policy.Description,
                SourceType = "Inline",
                SourceRoleName = null
            };
        }

        return new UserEffectivePermissionsDto
        {
            UserId = user.UserId,
            Email = user.Email,
            FullName = user.FullName,
            Status = user.Status,
            AssignedRoles = rolesMap.Values.ToList(),
            InlinePolicies = inlinePoliciesDto,
            EffectivePolicies = effectivePoliciesMap.Values.OrderBy(p => p.PolicyName).ToList()
        };
    }
}
