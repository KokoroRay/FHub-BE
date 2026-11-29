using System;
using System.Linq;
using MediatR;
using Identity.Application.DTOs.Staff;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.Staff.UpdateStaffStatus;

// Lệnh Admin thay đổi trạng thái tài khoản nhân sự (ACTIVE, SUSPENDED, LOCKED, PENDING, DELETED).
public record UpdateStaffStatusCommand(
    long TargetStaffId,
    string NewStatus,
    string Reason,
    long? AdminActorId = null
) : IRequest<StaffDetailDto>;

// Handler xử lý cập nhật trạng thái nhân sự, chặn tự đình chỉ/khóa và chặn vô hiệu hóa Admin cuối cùng.
public sealed class UpdateStaffStatusCommandHandler
    : IRequestHandler<UpdateStaffStatusCommand, StaffDetailDto>
{
    private readonly IStaffRepository _staffRepository;

    public UpdateStaffStatusCommandHandler(IStaffRepository staffRepository)
    {
        _staffRepository = staffRepository;
    }

    public async Task<StaffDetailDto> Handle(
        UpdateStaffStatusCommand request,
        CancellationToken cancellationToken)
    {
        // Bước 1: Kiểm tra StaffId, trạng thái hợp lệ và lý do thay đổi
        if (request.TargetStaffId <= 0)
        {
            throw new IdentityValidationException(nameof(request.TargetStaffId), "Staff ID must be greater than 0.");
        }

        var normalizedNewStatus = request.NewStatus?.Trim().ToUpperInvariant()
            ?? throw new IdentityValidationException(nameof(request.NewStatus), "New status cannot be empty.");

        if (!AccountStatusConstants.All.Any(s => s.Equals(normalizedNewStatus, StringComparison.OrdinalIgnoreCase)))
        {
            throw new IdentityValidationException(
                nameof(request.NewStatus),
                $"Status '{request.NewStatus}' is invalid. Allowed statuses: {string.Join(", ", AccountStatusConstants.All)}.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 5)
        {
            throw new IdentityValidationException(
                nameof(request.Reason),
                "Reason is required and must be at least 5 characters long.");
        }

        // Bước 2: Chặn Admin tự đình chỉ, khóa hoặc xóa tài khoản của chính mình
        if (request.AdminActorId.HasValue && request.AdminActorId.Value == request.TargetStaffId)
        {
            if (normalizedNewStatus.Equals(AccountStatusConstants.Suspended, StringComparison.OrdinalIgnoreCase)
                || normalizedNewStatus.Equals(AccountStatusConstants.Locked, StringComparison.OrdinalIgnoreCase)
                || normalizedNewStatus.Equals(AccountStatusConstants.Deleted, StringComparison.OrdinalIgnoreCase))
            {
                throw new ForbiddenException("Administrators are not permitted to suspend, lock, or delete their own accounts.");
            }
        }

        // Bước 3: Tìm nhân sự và chặn cập nhật nếu tài khoản đã bị xóa mềm
        var staff = await _staffRepository.GetByIdAsync(request.TargetStaffId, cancellationToken);
        if (staff == null)
        {
            throw new NotFoundException(nameof(Identity.Domain.Entities.Staff), request.TargetStaffId);
        }

        if (staff.AccountStatus.Equals(AccountStatusConstants.Deleted, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException($"Staff account '{request.TargetStaffId}' has already been deleted.");
        }

        // Bước 4: Kiểm tra idempotent nếu trạng thái mới trùng với trạng thái hiện tại
        if (staff.AccountStatus.Equals(normalizedNewStatus, StringComparison.OrdinalIgnoreCase))
        {
            var current = await _staffRepository.GetStaffDetailAsync(request.TargetStaffId, cancellationToken);
            return current ?? throw new NotFoundException(nameof(Identity.Domain.Entities.Staff), request.TargetStaffId);
        }

        // Bước 5: Bảo vệ Admin đang hoạt động cuối cùng trong hệ thống
        var roleCode = staff.Role?.RoleCode ?? await _staffRepository.GetRoleCodeByStaffIdAsync(staff.StaffId, cancellationToken);
        if (string.Equals(roleCode, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
        {
            if (normalizedNewStatus.Equals(AccountStatusConstants.Suspended, StringComparison.OrdinalIgnoreCase)
                || normalizedNewStatus.Equals(AccountStatusConstants.Locked, StringComparison.OrdinalIgnoreCase)
                || normalizedNewStatus.Equals(AccountStatusConstants.Deleted, StringComparison.OrdinalIgnoreCase))
            {
                var activeAdmins = await _staffRepository.CountActiveAdminsAsync(cancellationToken);
                if (activeAdmins <= 1)
                {
                    throw new ConflictException("Cannot deactivate, suspend, or lock the last remaining active Administrator in the system.");
                }
            }
        }

        // Bước 6: Cập nhật trạng thái trong repository, lưu DB và trả về chi tiết mới nhất
        await _staffRepository.UpdateAccountStatusAsync(
            staffId: request.TargetStaffId,
            newStatus: normalizedNewStatus,
            reason: request.Reason.Trim(),
            changeSource: ChangeSourceConstants.AdminAction,
            adminActorId: request.AdminActorId,
            cancellationToken: cancellationToken);

        await _staffRepository.SaveChangesAsync(cancellationToken);

        var detail = await _staffRepository.GetStaffDetailAsync(request.TargetStaffId, cancellationToken);
        return detail ?? throw new NotFoundException(nameof(Identity.Domain.Entities.Staff), request.TargetStaffId);
    }
}
