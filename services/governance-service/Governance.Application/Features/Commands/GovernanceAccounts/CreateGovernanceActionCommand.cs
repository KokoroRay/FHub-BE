using AutoMapper;
using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.GovernanceAccounts;

// Lệnh áp dụng hành động quản trị (SUSPEND, MUTE, WARN) lên tài khoản và lưu vết vào GovernanceActions.
public sealed record CreateGovernanceActionCommand(
    long TargetAccountId,
    long PerformedByAccountId,
    string ActionType,
    string Reason,
    DateTime? ExpiresAt) : IRequest<GovernanceActionDto>;

// Handler xử lý lệnh áp dụng chế tài/hành động quản trị lên tài khoản mục tiêu.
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
        // Bước 1: Kiểm tra loại hành động quản trị hợp lệ
        if (!AllowedActionTypes.Contains(request.ActionType))
            throw new ArgumentException($"ActionType '{request.ActionType}' is not supported. Allowed: SUSPEND, MUTE, WARN.");

        // Bước 2: Tải tài khoản mục tiêu và tài khoản người thực hiện
        var target = await _accountRepository.GetByIdAsync(request.TargetAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.TargetAccountId);

        var performer = await _accountRepository.GetByIdAsync(request.PerformedByAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.PerformedByAccountId);

        // Chặn quản trị viên tự áp dụng hành động quản trị lên chính mình
        if (target.GovernanceAccountId == performer.GovernanceAccountId)
            throw new ConflictException("An admin cannot apply a governance action against their own account.");

        // Bước 3: Nếu là SUSPEND thì vô hiệu hóa tài khoản mục tiêu
        if (request.ActionType.Equals("SUSPEND", StringComparison.OrdinalIgnoreCase))
        {
            if (!target.IsActive)
                throw new ConflictException($"GovernanceAccount '{request.TargetAccountId}' is already suspended.");

            target.IsActive = false;
            target.UpdatedAt = DateTime.UtcNow;
        }

        // Bước 4: Tạo bản ghi hành động quản trị và lưu thay đổi vào CSDL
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
