using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.RolePolicies.Commands;

public record AttachPolicyToRoleCommand(int RoleId, AttachPolicyToRoleRequest Request) : IRequest<RolePolicyDto>;

public class AttachPolicyToRoleCommandHandler : IRequestHandler<AttachPolicyToRoleCommand, RolePolicyDto>
{
    private readonly IIdentityDbContext _context;

    public AttachPolicyToRoleCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<RolePolicyDto> Handle(AttachPolicyToRoleCommand command, CancellationToken cancellationToken)
    {
        var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleId == command.RoleId, cancellationToken);
        if (role == null)
        {
            throw new NotFoundException("Role", command.RoleId);
        }

        var policy = await _context.Policies.FirstOrDefaultAsync(p => p.PolicyId == command.Request.PolicyId, cancellationToken);
        if (policy == null)
        {
            throw new NotFoundException("Policy", command.Request.PolicyId);
        }

        var existing = await _context.RolePolicies
            .FirstOrDefaultAsync(rp => rp.RoleId == command.RoleId && rp.PolicyId == command.Request.PolicyId, cancellationToken);

        if (existing != null)
        {
            return new RolePolicyDto
            {
                RolePolicyId = existing.RolePolicyId,
                RoleId = role.RoleId,
                RoleName = role.RoleName,
                PolicyId = policy.PolicyId,
                PolicyName = policy.PolicyName,
                PolicyDescription = policy.Description,
                AssignedAt = existing.AssignedAt
            };
        }

        var rolePolicy = new RolePolicy
        {
            RoleId = role.RoleId,
            PolicyId = policy.PolicyId,
            AssignedAt = DateTime.UtcNow
        };

        await _context.RolePolicies.AddAsync(rolePolicy, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new RolePolicyDto
        {
            RolePolicyId = rolePolicy.RolePolicyId,
            RoleId = role.RoleId,
            RoleName = role.RoleName,
            PolicyId = policy.PolicyId,
            PolicyName = policy.PolicyName,
            PolicyDescription = policy.Description,
            AssignedAt = rolePolicy.AssignedAt
        };
    }
}
