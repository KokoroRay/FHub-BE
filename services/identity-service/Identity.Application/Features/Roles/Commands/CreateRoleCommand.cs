using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Roles.Commands;

public record CreateRoleCommand(CreateRoleRequest Request) : IRequest<RoleDetailDto>;

public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, RoleDetailDto>
{
    private readonly IIdentityDbContext _context;

    public CreateRoleCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<RoleDetailDto> Handle(CreateRoleCommand command, CancellationToken cancellationToken)
    {
        var req = command.Request;
        var trimmedName = req.RoleName.Trim();

        var exists = await _context.Roles
            .AnyAsync(r => r.RoleName.ToLower() == trimmedName.ToLower(), cancellationToken);

        if (exists)
        {
            throw new ConflictException($"Role with name '{trimmedName}' already exists.");
        }

        var role = new Role
        {
            RoleName = trimmedName,
            Description = req.Description?.Trim(),
            IsSystemRole = false,
            CreatedAt = DateTime.UtcNow
        };

        var attachedPolicies = new List<Policy>();

        if (req.InitialPolicyIds != null && req.InitialPolicyIds.Any())
        {
            var distinctIds = req.InitialPolicyIds.Distinct().ToList();
            var validPolicies = await _context.Policies
                .Where(p => distinctIds.Contains(p.PolicyId))
                .ToListAsync(cancellationToken);

            if (validPolicies.Count != distinctIds.Count)
            {
                var foundIds = validPolicies.Select(p => p.PolicyId).ToHashSet();
                var missingIds = distinctIds.Where(id => !foundIds.Contains(id));
                throw new BadRequestException($"The following Policy IDs do not exist: {string.Join(", ", missingIds)}");
            }

            attachedPolicies = validPolicies;
            foreach (var policy in validPolicies)
            {
                role.RolePolicies.Add(new RolePolicy
                {
                    Policy = policy,
                    Role = role,
                    AssignedAt = DateTime.UtcNow
                });
            }
        }

        await _context.Roles.AddAsync(role, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new RoleDetailDto
        {
            RoleId = role.RoleId,
            RoleName = role.RoleName,
            Description = role.Description,
            IsSystemRole = role.IsSystemRole,
            CreatedAt = role.CreatedAt,
            UpdatedAt = role.UpdatedAt,
            PoliciesCount = role.RolePolicies.Count,
            UsersCount = 0,
            Policies = attachedPolicies.Select(p => new PolicyDto
            {
                PolicyId = p.PolicyId,
                PolicyName = p.PolicyName,
                Description = p.Description,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            }).ToList()
        };
    }
}
