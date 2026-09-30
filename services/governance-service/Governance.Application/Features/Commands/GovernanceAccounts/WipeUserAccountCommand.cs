using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.GovernanceAccounts;

/// <summary>
/// Command: Permanently deactivate a governance account and record a WIPE_DATA governance action.
/// This is a soft-wipe: the GovernanceAccount.IsActive is set to false and an audit entry is written.
/// Actual cross-service data erasure is the responsibility of downstream services (event-driven).
/// </summary>
public sealed record WipeUserAccountCommand(
    long TargetAccountId,
    long PerformedByAccountId,
    string Reason) : IRequest;

public sealed class WipeUserAccountHandler : IRequestHandler<WipeUserAccountCommand>
{
    private readonly IGovernanceAccountRepository _accountRepository;
    private readonly IGovernanceActionRepository _actionRepository;

    public WipeUserAccountHandler(
        IGovernanceAccountRepository accountRepository,
        IGovernanceActionRepository actionRepository)
    {
        _accountRepository = accountRepository;
        _actionRepository = actionRepository;
    }

    public async Task Handle(WipeUserAccountCommand request, CancellationToken cancellationToken)
    {
        var target = await _accountRepository.GetByIdAsync(request.TargetAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.TargetAccountId);

        var performer = await _accountRepository.GetByIdAsync(request.PerformedByAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.PerformedByAccountId);

        // Self-wipe guard
        if (target.GovernanceAccountId == performer.GovernanceAccountId)
            throw new ConflictException("An admin cannot wipe their own account.");

        // Soft-deactivate
        target.IsActive = false;
        target.UpdatedAt = DateTime.UtcNow;

        var action = new GovernanceAction
        {
            PerformedByAccountId = request.PerformedByAccountId,
            TargetAccountId = request.TargetAccountId,
            TargetType = "ACCOUNT",
            TargetId = request.TargetAccountId,
            ActionType = "WIPE_DATA",
            Reason = request.Reason,
            StartsAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        await _actionRepository.AddAsync(action, cancellationToken);
        await _accountRepository.SaveChangesAsync(cancellationToken);
        await _actionRepository.SaveChangesAsync(cancellationToken);
    }
}
