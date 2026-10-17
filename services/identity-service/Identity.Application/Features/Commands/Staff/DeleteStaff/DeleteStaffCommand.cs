using System;
using MediatR;
using Identity.Application.DTOs.Common;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.Staff.DeleteStaff;

public record DeleteStaffCommand(
    long TargetStaffId,
    string Reason,
    long? AdminActorId = null
) : IRequest<ApiResponse>;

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
        // ── 1. Input Validation ─────────────────────────────────────────────
        if (request.TargetStaffId <= 0)
        {
            throw new IdentityValidationException(nameof(request.TargetStaffId), "Staff ID must be greater than 0.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 5)
        {
            throw new IdentityValidationException(nameof(request.Reason), "Reason is required and must be at least 5 characters long.");
        }

        // ── 2. Guard: Self-Deletion Guard ───────────────────────────────────
        if (request.AdminActorId.HasValue && request.AdminActorId.Value == request.TargetStaffId)
        {
            throw new ForbiddenException("Administrators are not permitted to delete their own account.");
        }

        // ── 3. Find Staff & Guard: Idempotent Check ─────────────────────────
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

        // ── 4. Guard: Last Admin Protection ─────────────────────────────────
        var roleCode = staff.Role?.RoleCode ?? await _staffRepository.GetRoleCodeByStaffIdAsync(staff.StaffId, cancellationToken);
        if (string.Equals(roleCode, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
        {
            var activeAdmins = await _staffRepository.CountActiveAdminsAsync(cancellationToken);
            if (activeAdmins <= 1)
            {
                throw new ConflictException("Cannot delete the last remaining active Administrator in the system.");
            }
        }

        // ── 5. Soft Delete via Repository ───────────────────────────────────
        await _staffRepository.SoftDeleteAsync(
            staffId: request.TargetStaffId,
            reason: request.Reason.Trim(),
            adminActorId: request.AdminActorId,
            cancellationToken: cancellationToken);

        await _staffRepository.SaveChangesAsync(cancellationToken);

        return ApiResponse.Ok($"Tài khoản cán bộ '{request.TargetStaffId}' đã được xóa thành công.");
    }
}
