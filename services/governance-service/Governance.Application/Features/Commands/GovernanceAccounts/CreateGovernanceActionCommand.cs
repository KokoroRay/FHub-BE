using AutoMapper;
using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.GovernanceAccounts;

/// <summary>
/// Command: Apply a governance action (SUSPEND, MUTE, WARN) against a governance account.
/// - SUSPEND also sets IsActive = false on the target account.
/// - All actions are persisted to GovernanceActions for full audit trail.
/// </summary>
public sealed record CreateGovernanceActionCommand(
    long TargetAccountId,
    long PerformedByAccountId,
    string ActionType,
    string Reason,
    DateTime? ExpiresAt) : IRequest<GovernanceActionDto>;

public sealed class CreateGovernanceActionHandler
    : IRequestHandler<CreateGovernanceActionCommand, GovernanceActionDto>
{
    private static readonly HashSet<string> AllowedActionTypes =
        new(StringComparer.OrdinalIgnoreCase) { "SUSPEND", "MUTE", "WARN" };

    private readonly IGovernanceAccountRepository _accountRepository;
    private readonly IGovernanceActionRepository _actionRepository;
    private readonly IMapper _mapper;

    public CreateGovernanceActionHandler(
        IGovernanceAccountRepository accountRepository,
        IGovernanceActionRepository actionRepository,
        IMapper mapper)
    {
        _accountRepository = accountRepository;
        _actionRepository = actionRepository;
        _mapper = mapper;
    }

    public async Task<GovernanceActionDto> Handle(
        CreateGovernanceActionCommand request,
        CancellationToken cancellationToken)
    {
        if (!AllowedActionTypes.Contains(request.ActionType))
            throw new ArgumentException($"ActionType '{request.ActionType}' is not supported. Allowed: SUSPEND, MUTE, WARN.");

        var target = await _accountRepository.GetByIdAsync(request.TargetAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.TargetAccountId);

        var performer = await _accountRepository.GetByIdAsync(request.PerformedByAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.PerformedByAccountId);

        // Self-action guard — admin cannot suspend themselves
        if (target.GovernanceAccountId == performer.GovernanceAccountId)
            throw new ConflictException("An admin cannot apply a governance action against their own account.");

        // If SUSPEND, deactivate the account
        if (request.ActionType.Equals("SUSPEND", StringComparison.OrdinalIgnoreCase))
        {
            if (!target.IsActive)
                throw new ConflictException($"GovernanceAccount '{request.TargetAccountId}' is already suspended.");

            target.IsActive = false;
            target.UpdatedAt = DateTime.UtcNow;
        }

        var action = new GovernanceAction
        {
            PerformedByAccountId = request.PerformedByAccountId,
            TargetAccountId = request.TargetAccountId,
            TargetType = "ACCOUNT",
            TargetId = request.TargetAccountId,
            ActionType = request.ActionType.ToUpperInvariant(),
            Reason = request.Reason,
            StartsAt = DateTime.UtcNow,
            ExpiresAt = request.ExpiresAt,
            CreatedAt = DateTime.UtcNow
        };

        await _actionRepository.AddAsync(action, cancellationToken);
        await _accountRepository.SaveChangesAsync(cancellationToken);
        await _actionRepository.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<GovernanceActionDto>(action);
        return dto;
    }
}
