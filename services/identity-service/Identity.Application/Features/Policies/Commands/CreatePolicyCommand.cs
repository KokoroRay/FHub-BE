using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Policies.Commands;

public record CreatePolicyCommand(CreatePolicyRequest Request) : IRequest<PolicyDto>;

public class CreatePolicyCommandHandler : IRequestHandler<CreatePolicyCommand, PolicyDto>
{
    private readonly IIdentityDbContext _context;

    public CreatePolicyCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<PolicyDto> Handle(CreatePolicyCommand command, CancellationToken cancellationToken)
    {
        var req = command.Request;
        var trimmedName = req.PolicyName.Trim();

        var exists = await _context.Policies
            .AnyAsync(p => p.PolicyName.ToLower() == trimmedName.ToLower(), cancellationToken);

        if (exists)
        {
            throw new ConflictException($"Policy with name '{trimmedName}' already exists.");
        }

        var policy = new Policy
        {
            PolicyName = trimmedName,
            Description = req.Description?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        await _context.Policies.AddAsync(policy, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new PolicyDto
        {
            PolicyId = policy.PolicyId,
            PolicyName = policy.PolicyName,
            Description = policy.Description,
            CreatedAt = policy.CreatedAt,
            UpdatedAt = policy.UpdatedAt,
            AttachedRolesCount = 0,
            AttachedUsersCount = 0
        };
    }
}
