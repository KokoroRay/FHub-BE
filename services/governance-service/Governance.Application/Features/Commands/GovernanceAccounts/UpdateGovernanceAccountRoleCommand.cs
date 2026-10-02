using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.GovernanceAccounts;

public sealed record UpdateGovernanceAccountRoleCommand(
    long TargetAccountId,
    string GovernanceRole,
    long PerformedByAccountId) : IRequest<GovernanceAccountDto>;

public sealed class UpdateGovernanceAccountRoleHandler : IRequestHandler<UpdateGovernanceAccountRoleCommand, GovernanceAccountDto>
{
    private readonly IGovernanceAccountRepository _accountRepository;
    private readonly IGovernanceActionRepository _actionRepository;

    private static readonly HashSet<string> AllowedRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "USER",
        "STUDENT",
        "COMMUNITYMODERATOR",
        "COMMUNITY_MODERATOR",
        "MODERATOR",
        "STAFF",
        "ADMIN"
    };

    public UpdateGovernanceAccountRoleHandler(
        IGovernanceAccountRepository accountRepository,
        IGovernanceActionRepository actionRepository)
    {
        _accountRepository = accountRepository;
        _actionRepository = actionRepository;
    }

    public async Task<GovernanceAccountDto> Handle(UpdateGovernanceAccountRoleCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.GovernanceRole))
        {
            throw new GovernanceValidationException("Role", "Governance role cannot be empty.");
        }

        var normalizedRole = request.GovernanceRole.Trim().ToUpperInvariant();
        if (!AllowedRoles.Contains(normalizedRole))
        {
            throw new GovernanceValidationException("Role", $"Invalid governance role '{request.GovernanceRole}'. Allowed: USER, COMMUNITYMODERATOR, STAFF, ADMIN.");
        }

        // Map synonyms to standard values
        if (normalizedRole is "COMMUNITY_MODERATOR" or "MODERATOR")
        {
            normalizedRole = "COMMUNITYMODERATOR";
        }
        else if (normalizedRole is "STUDENT")
        {
            normalizedRole = "USER";
        }

        var target = await _accountRepository.GetByIdAsync(request.TargetAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.TargetAccountId);

        target.GovernanceRole = normalizedRole;
        target.UpdatedAt = DateTime.UtcNow;

        var action = new GovernanceAction
        {
            PerformedByAccountId = request.PerformedByAccountId,
            TargetAccountId = request.TargetAccountId,
            TargetType = "ACCOUNT",
            TargetId = request.TargetAccountId,
            ActionType = "UPDATE_ROLE",
            Reason = $"Governance role updated to '{normalizedRole}'",
            StartsAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        await _actionRepository.AddAsync(action, cancellationToken);
        await _accountRepository.SaveChangesAsync(cancellationToken);

        return new GovernanceAccountDto
        {
            GovernanceAccountId = target.GovernanceAccountId,
            UserId = target.UserId,
            GovernanceRole = target.GovernanceRole,
            IsActive = target.IsActive,
            CreatedAt = target.CreatedAt,
            UpdatedAt = target.UpdatedAt
        };
    }
}
