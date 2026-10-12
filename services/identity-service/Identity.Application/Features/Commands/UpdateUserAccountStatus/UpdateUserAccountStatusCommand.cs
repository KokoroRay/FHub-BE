using MediatR;
using Identity.Application.DTOs.Users;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.UpdateUserAccountStatus;

/// <summary>
/// Lệnh: Admin thay đổi trạng thái tài khoản của người dùng (ACTIVE, SUSPENDED, LOCKED, PENDING).
/// Nếu đổi thành SUSPENDED hoặc DELETED, hệ thống sẽ tự động thu hồi (revoke) toàn bộ session đang hoạt động.
/// </summary>
public record UpdateUserAccountStatusCommand(
    long TargetUserId,
    string NewStatus,
    string Reason,
    long? AdminActorId = null
) : IRequest<UserDetailDto>;

public sealed class UpdateUserAccountStatusCommandHandler
    : IRequestHandler<UpdateUserAccountStatusCommand, UserDetailDto>
{
    private readonly IUserRepository _userRepository;

    public UpdateUserAccountStatusCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserDetailDto> Handle(
        UpdateUserAccountStatusCommand request,
        CancellationToken cancellationToken)
    {
        // ── Bước 1: Validate dữ liệu đầu vào ──────────────────────────────────
        if (request.TargetUserId <= 0)
            throw new IdentityValidationException(
                nameof(request.TargetUserId),
                "ID người dùng phải lớn hơn 0.");

        var normalizedNewStatus = request.NewStatus?.Trim().ToUpperInvariant()
            ?? throw new IdentityValidationException(nameof(request.NewStatus), "Trạng thái mới không được để trống.");

        // Kiểm tra xem trạng thái mới có nằm trong danh sách cho phép không
        if (!AccountStatusConstants.All.Any(s => s.Equals(normalizedNewStatus, StringComparison.OrdinalIgnoreCase)))
            throw new IdentityValidationException(
                nameof(request.NewStatus),
                $"Trạng thái '{request.NewStatus}' không hợp lệ. Các trạng thái cho phép: {string.Join(", ", AccountStatusConstants.All)}.");

        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 5)
            throw new IdentityValidationException(
                nameof(request.Reason),
                "Bắt buộc phải có lý do thay đổi trạng thái (tối thiểu 5 ký tự).");

        // ── Bước 2: Tải thông tin người dùng từ DB ────────────────────────────
        var user = await _userRepository.GetByIdAsync(request.TargetUserId, cancellationToken);
        if (user == null)
            throw new NotFoundException(nameof(User), request.TargetUserId);

        // Guard: Không được phép dùng API này để đổi trạng thái của tài khoản đã bị Delete
        if (user.AccountStatus.Equals(AccountStatusConstants.Deleted, StringComparison.OrdinalIgnoreCase))
            throw new ConflictException(
                $"Tài khoản '{request.TargetUserId}' đã bị xóa mềm, không thể thay đổi trạng thái được nữa.");

        // Guard: Idempotent - Nếu trạng thái mới giống hệt trạng thái cũ thì không cần làm gì, báo thành công
        if (user.AccountStatus.Equals(normalizedNewStatus, StringComparison.OrdinalIgnoreCase))
        {
            var current = await _userRepository.GetUserDetailAsync(request.TargetUserId, cancellationToken);
            return current ?? throw new NotFoundException(nameof(User), request.TargetUserId);
        }

        // ── Bước 3: Lưu xuống Repository ──────────────────────────────────────
        await _userRepository.UpdateAccountStatusAsync(
            userId: request.TargetUserId,
            newStatus: normalizedNewStatus,
            reason: request.Reason.Trim(),
            changeSource: ChangeSourceConstants.AdminAction,
            adminActorId: request.AdminActorId,
            cancellationToken: cancellationToken);

        await _userRepository.SaveChangesAsync(cancellationToken);

        // ── Bước 4: Lấy lại thông tin chi tiết (đã bao gồm lịch sử) để trả về ──
        var detail = await _userRepository.GetUserDetailAsync(request.TargetUserId, cancellationToken);
        return detail ?? throw new NotFoundException(nameof(User), request.TargetUserId);
    }
}
