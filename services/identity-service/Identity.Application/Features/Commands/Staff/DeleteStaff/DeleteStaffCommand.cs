using System;
using MediatR;
using Identity.Application.DTOs.Common;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.Staff.DeleteStaff;

// Lệnh Admin xóa mềm tài khoản nhân sự.
public record DeleteStaffCommand(
    long TargetStaffId,
    string Reason,
    long? AdminActorId = null
) : IRequest<ApiResponse>;

// Handler xử lý xóa mềm nhân sự, chặn tự xóa và chặn xóa Admin đang hoạt động cuối cùng.
public sealed class DeleteStaffCommandHandler
    : IRequestHandler<DeleteStaffCommand, ApiResponse>
{
    private readonly IStaffRepository _staffRepository;

    public DeleteStaffCommandHandler(IStaffRepository staffRepository)
    {
        _staffRepository = staffRepository;
    }

    public async Task<ApiResponse> Handle(
        DeleteStaffCommand request,
        CancellationToken cancellationToken)
    {
        // Bước 1: Kiểm tra StaffId và lý do xóa hợp lệ
        if (request.TargetStaffId <= 0)
        {
            throw new IdentityValidationException(nameof(request.TargetStaffId), "Staff ID must be greater than 0.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 5)
        {
            throw new IdentityValidationException(nameof(request.Reason), "Reason is required and must be at least 5 characters long.");
        }

        // Bước 2: Chặn Admin tự xóa tài khoản của chính mình
        if (request.AdminActorId.HasValue && request.AdminActorId.Value == request.TargetStaffId)
        {
            throw new ForbiddenException("Administrators are not permitted to delete their own account.");
        }

        // Bước 3: Tìm nhân sự và xử lý idempotent nếu tài khoản đã bị xóa trước đó
        var staff = await _staffRepository.GetByIdAsync(request.TargetStaffId, cancellationToken);
        if (staff == null)
        {
            throw new NotFoundException(nameof(Identity.Domain.Entities.Staff), request.TargetStaffId);
        }

        if (staff.AccountStatus.Equals(AccountStatusConstants.Deleted, StringComparison.OrdinalIgnoreCase)
            && staff.DeletedAt.HasValue)
        {
            return ApiResponse.Ok($"Staff account '{request.TargetStaffId}' was already deleted.");
        }

        // Bước 4: Không cho phép xóa Admin đang hoạt động cuối cùng trong hệ thống
        var roleCode = staff.Role?.RoleCode ?? await _staffRepository.GetRoleCodeByStaffIdAsync(staff.StaffId, cancellationToken);
        if (string.Equals(roleCode, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
        {
            var activeAdmins = await _staffRepository.CountActiveAdminsAsync(cancellationToken);
            if (activeAdmins <= 1)
            {
                throw new ConflictException("Cannot delete the last remaining active Administrator in the system.");
            }
        }

        // Bước 5: Thực hiện xóa mềm qua repository và lưu thay đổi
        await _staffRepository.SoftDeleteAsync(
            staffId: request.TargetStaffId,
            reason: request.Reason.Trim(),
            adminActorId: request.AdminActorId,
            cancellationToken: cancellationToken);

        await _staffRepository.SaveChangesAsync(cancellationToken);

        return ApiResponse.Ok($"Tài khoản cán bộ '{request.TargetStaffId}' đã được xóa thành công.");
    }
}
