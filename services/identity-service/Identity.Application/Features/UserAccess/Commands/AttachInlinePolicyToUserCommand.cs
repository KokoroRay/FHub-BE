using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.UserAccess.Commands;

public record AttachInlinePolicyToUserCommand(int UserId, AttachInlinePolicyToUserRequest Request) : IRequest<UserPolicyDto>;

public class AttachInlinePolicyToUserCommandHandler : IRequestHandler<AttachInlinePolicyToUserCommand, UserPolicyDto>
{
    private readonly IIdentityDbContext _context;

    public AttachInlinePolicyToUserCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<UserPolicyDto> Handle(AttachInlinePolicyToUserCommand command, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == command.UserId, cancellationToken);
        if (user == null)
        {
            throw new NotFoundException("User", command.UserId);
        }

        var policy = await _context.Policies.FirstOrDefaultAsync(p => p.PolicyId == command.Request.PolicyId, cancellationToken);
        if (policy == null)
        {
            throw new NotFoundException("Policy", command.Request.PolicyId);
        }

        var existing = await _context.UserPolicies
            .FirstOrDefaultAsync(up => up.UserId == command.UserId && up.PolicyId == command.Request.PolicyId, cancellationToken);

        if (existing != null)
        {
            return new UserPolicyDto
            {
                UserPolicyId = existing.UserPolicyId,
                UserId = user.UserId,
                UserEmail = user.Email,
                UserFullName = user.FullName,
                PolicyId = policy.PolicyId,
                PolicyName = policy.PolicyName,
                PolicyDescription = policy.Description,
                AssignedAt = existing.AssignedAt
            };
        }

        var userPolicy = new UserPolicy
        {
            UserId = user.UserId,
            PolicyId = policy.PolicyId,
            AssignedAt = DateTime.UtcNow
        };

        await _context.UserPolicies.AddAsync(userPolicy, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new UserPolicyDto
        {
            UserPolicyId = userPolicy.UserPolicyId,
            UserId = user.UserId,
            UserEmail = user.Email,
            UserFullName = user.FullName,
            PolicyId = policy.PolicyId,
            PolicyName = policy.PolicyName,
            PolicyDescription = policy.Description,
            AssignedAt = userPolicy.AssignedAt
        };
    }
}
