using MediatR;
using Identity.Application.DTOs.Common;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.DeleteUserAccount;

/// <summary>
/// Lệnh: Admin thực hiện xóa mềm (soft-delete) tài khoản người dùng.
/// Hành động này sẽ chuyển trạng thái (AccountStatus) sang DELETED, cập nhật DeletedAt = now,
/// ghi lại lịch sử vào AccountStatusHistory và tự động thu hồi (revoke) toàn bộ session đang active.
/// Lưu ý: Admin không thể dùng API này để tự xóa tài khoản của chính mình.
/// </summary>
public record DeleteUserAccountCommand(
    long TargetUserId,
    string Reason,
    long? AdminActorId = null
) : IRequest<ApiResponse>;

public sealed class DeleteUserAccountCommandHandler
    : IRequestHandler<DeleteUserAccountCommand, ApiResponse>
{
    private readonly IUserRepository _userRepository;

    public DeleteUserAccountCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<ApiResponse> Handle(
        DeleteUserAccountCommand request,
        CancellationToken cancellationToken)
    {
        // ── Bước 1: Validate dữ liệu đầu vào ──────────────────────────────────
        if (request.TargetUserId <= 0)
            throw new IdentityValidationException(
                nameof(request.TargetUserId),
                "ID người dùng cần xóa phải lớn hơn 0.");

        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 5)
            throw new IdentityValidationException(
                nameof(request.Reason),
                "Bắt buộc phải nhập lý do xóa (tối thiểu 5 ký tự).");

        // ── Bước 2: Bảo vệ an toàn - Admin không được tự xóa tài khoản mình ──
        if (request.AdminActorId.HasValue && request.AdminActorId.Value == request.TargetUserId)
            throw new ForbiddenException("Không được phép tự xóa tài khoản quản trị của chính mình.");

        // ── Bước 3: Tìm user trong cơ sở dữ liệu ─────────────────────────────
        var user = await _userRepository.GetByIdAsync(request.TargetUserId, cancellationToken);
        if (user == null)
            throw new NotFoundException(nameof(User), request.TargetUserId);

        // ── Bước 4: Kiểm tra Idempotent (nếu đã xóa rồi thì báo thành công luôn) 
        if (user.AccountStatus.Equals(AccountStatusConstants.Deleted, StringComparison.OrdinalIgnoreCase)
            && user.DeletedAt.HasValue)
        {
            return ApiResponse.Ok($"Tài khoản '{request.TargetUserId}' đã bị xóa trước đó.");
        }

        // ── Bước 5: Bảo vệ an toàn - Không được xóa Admin duy nhất còn lại ──
        var roles = await _userRepository.GetRolesByUserIdAsync(request.TargetUserId, cancellationToken);
        if (roles.Any(r => r.Equals(RoleConstants.Admin, StringComparison.OrdinalIgnoreCase)))
        {
            var adminCount = await _userRepository.CountActiveAdminsAsync(cancellationToken);
            if (adminCount <= 1)
                throw new ConflictException(
                    "Không thể xóa tài khoản Quản trị viên (Admin) cuối cùng của hệ thống.");
        }

        // ── Bước 6: Gọi repository để thực hiện Soft-Delete ──────────────────
        await _userRepository.SoftDeleteAsync(
            userId: request.TargetUserId,
            reason: request.Reason.Trim(),
            adminActorId: request.AdminActorId,
            cancellationToken: cancellationToken);

        await _userRepository.SaveChangesAsync(cancellationToken);

        return ApiResponse.Ok($"Tài khoản '{request.TargetUserId}' đã được xóa thành công.");
    }
}
