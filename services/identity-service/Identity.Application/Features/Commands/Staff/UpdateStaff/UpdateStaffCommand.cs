using System;
using MediatR;
using Identity.Application.DTOs.Staff;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.Staff.UpdateStaff;

public record UpdateStaffCommand(
    long StaffId,
    string? FullName = null,
    string? Department = null,
    string? Campus = null,
    string? Role = null,
    long? AdminActorId = null
) : IRequest<StaffDetailDto>;

public class UpdateStaffCommandHandler : IRequestHandler<UpdateStaffCommand, StaffDetailDto>
{
    private readonly IStaffRepository _staffRepository;

    public UpdateStaffCommandHandler(IStaffRepository staffRepository)
    {
        _staffRepository = staffRepository;
    }

    public async Task<StaffDetailDto> Handle(UpdateStaffCommand request, CancellationToken cancellationToken)
    {
        if (request.StaffId <= 0)
        {
            throw new IdentityValidationException(nameof(request.StaffId), "Staff ID must be greater than 0.");
        }

        var staff = await _staffRepository.GetByIdAsync(request.StaffId, cancellationToken);
        if (staff == null)
        {
            throw new NotFoundException(nameof(Identity.Domain.Entities.Staff), request.StaffId);
        }

        if (staff.AccountStatus.Equals(AccountStatusConstants.Deleted, StringComparison.OrdinalIgnoreCase)
            || staff.DeletedAt.HasValue)
        {
            throw new ConflictException($"Staff account '{request.StaffId}' has been deleted and cannot be modified.");
        }

        // ── 1. Role Change & Last Admin Guard ───────────────────────────────
        if (!string.IsNullOrWhiteSpace(request.Role))
        {
            var roleCode = RoleConstants.NormalizeRole(request.Role);
            if (string.IsNullOrWhiteSpace(roleCode) || !RoleConstants.IsStaffRole(roleCode))
            {
                throw new IdentityValidationException(
                    nameof(request.Role),
                    $"Role '{request.Role}' is not allowed for Staff. Only operational roles ({string.Join(", ", RoleConstants.StaffRoles)}) are permitted.");
            }

            var currentRoleCode = staff.Role?.RoleCode ?? await _staffRepository.GetRoleCodeByStaffIdAsync(staff.StaffId, cancellationToken);
            if (!string.Equals(currentRoleCode, roleCode, StringComparison.OrdinalIgnoreCase))
            {
                // Guard: If demoting from Admin, ensure at least one other active Admin remains
                if (string.Equals(currentRoleCode, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
                {
                    var activeAdmins = await _staffRepository.CountActiveAdminsAsync(cancellationToken);
                    if (activeAdmins <= 1)
                    {
                        throw new ConflictException("Cannot demote the last remaining active Administrator in the system.");
                    }
                }

                var targetRole = await _staffRepository.GetRoleByCodeAsync(roleCode, cancellationToken);
                if (targetRole == null)
                {
                    throw new NotFoundException(nameof(Role), roleCode);
                }

                staff.RoleId = targetRole.RoleId;
                staff.Role = targetRole;

                await _staffRepository.EnsureGovernanceAccountAsync(staff.StaffId, roleCode, cancellationToken);
            }
        }

        // ── 2. Update Timestamp and Persist ────────────────────────────────
        staff.UpdatedAt = DateTime.UtcNow;

        await _staffRepository.SaveChangesAsync(cancellationToken);

        var detail = await _staffRepository.GetStaffDetailAsync(staff.StaffId, cancellationToken);
        if (detail == null)
        {
            throw new NotFoundException(nameof(Identity.Domain.Entities.Staff), staff.StaffId);
        }

        if (!string.IsNullOrWhiteSpace(request.FullName))
        {
            detail.FullName = request.FullName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Department))
        {
            detail.Department = request.Department.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Campus))
        {
            detail.Campus = request.Campus.Trim().ToUpperInvariant();
        }

        return detail;
    }
}
