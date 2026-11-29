using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.GovernanceAccounts;

// Lệnh vô hiệu hóa vĩnh viễn tài khoản (xóa mềm) và ghi nhận hành động WIPE_DATA để kiểm toán.
public sealed record WipeUserAccountCommand(
    long TargetAccountId,
    long PerformedByAccountId,
    string Reason) : IRequest;

// Handler xử lý lệnh xóa dữ liệu/vô hiệu hóa vĩnh viễn tài khoản người dùng.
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
        // Bước 1: Kiểm tra tồn tại tài khoản mục tiêu và người thực hiện
        var target = await _accountRepository.GetByIdAsync(request.TargetAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.TargetAccountId);

        var performer = await _accountRepository.GetByIdAsync(request.PerformedByAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.PerformedByAccountId);

        // Chặn quản trị viên tự xóa tài khoản của chính mình
        if (target.GovernanceAccountId == performer.GovernanceAccountId)
            throw new ConflictException("An admin cannot wipe their own account.");

        // Bước 2: Vô hiệu hóa mềm tài khoản mục tiêu
        target.IsActive = false;
        target.UpdatedAt = DateTime.UtcNow;

        // Bước 3: Ghi nhận hành động WIPE_DATA và lưu thay đổi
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
