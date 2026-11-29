using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.GovernanceAccounts;

// Lệnh cập nhật vai trò quản trị cho tài khoản.
public sealed record UpdateGovernanceAccountRoleCommand(
    long TargetAccountId,
    string GovernanceRole,
    long PerformedByAccountId) : IRequest<GovernanceAccountDto>;

// Handler xử lý cập nhật vai trò quản trị và ghi nhận hành động UPDATE_ROLE.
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
        // Bước 1: Kiểm tra và chuẩn hóa vai trò đầu vào
        if (string.IsNullOrWhiteSpace(request.GovernanceRole))
        {
            throw new GovernanceValidationException("Role", "Governance role cannot be empty.");
        }

        var normalizedRole = request.GovernanceRole.Trim().ToUpperInvariant();
        if (!AllowedRoles.Contains(normalizedRole))
        {
            throw new GovernanceValidationException("Role", $"Invalid governance role '{request.GovernanceRole}'. Allowed: USER, COMMUNITYMODERATOR, STAFF, ADMIN.");
        }

        // Quy đổi các tên vai trò tương đương về chuẩn thống nhất
        if (normalizedRole is "COMMUNITY_MODERATOR" or "MODERATOR")
        {
            normalizedRole = "COMMUNITYMODERATOR";
        }
        else if (normalizedRole is "STUDENT")
        {
            normalizedRole = "USER";
        }

        // Bước 2: Tải tài khoản mục tiêu và cập nhật vai trò mới
        var target = await _accountRepository.GetByIdAsync(request.TargetAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.TargetAccountId);

        target.GovernanceRole = normalizedRole;
        target.UpdatedAt = DateTime.UtcNow;

        // Bước 3: Lưu vết hành động thay đổi vai trò và ghi xuống CSDL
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
