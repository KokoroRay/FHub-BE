using System;
using System.Linq;
using MediatR;
using Identity.Application.DTOs.Staff;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.Staff.UpdateStaffStatus;

public record UpdateStaffStatusCommand(
    long TargetStaffId,
    string NewStatus,
    string Reason,
    long? AdminActorId = null
) : IRequest<StaffDetailDto>;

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
        // ── 1. Input Validation ─────────────────────────────────────────────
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

        // ── 2. Guard: Self-Action Guard ─────────────────────────────────────
        if (request.AdminActorId.HasValue && request.AdminActorId.Value == request.TargetStaffId)
        {
            if (normalizedNewStatus.Equals(AccountStatusConstants.Suspended, StringComparison.OrdinalIgnoreCase)
                || normalizedNewStatus.Equals(AccountStatusConstants.Locked, StringComparison.OrdinalIgnoreCase)
                || normalizedNewStatus.Equals(AccountStatusConstants.Deleted, StringComparison.OrdinalIgnoreCase))
            {
                throw new ForbiddenException("Administrators are not permitted to suspend, lock, or delete their own accounts.");
            }
        }

        // ── 3. Find Staff & Guard: Already Deleted ──────────────────────────
        var staff = await _staffRepository.GetByIdAsync(request.TargetStaffId, cancellationToken);
        if (staff == null)
        {
            throw new NotFoundException(nameof(Identity.Domain.Entities.Staff), request.TargetStaffId);
        }

        if (staff.AccountStatus.Equals(AccountStatusConstants.Deleted, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException($"Staff account '{request.TargetStaffId}' has already been deleted.");
        }

        // ── 4. Idempotency Check ────────────────────────────────────────────
        if (staff.AccountStatus.Equals(normalizedNewStatus, StringComparison.OrdinalIgnoreCase))
        {
            var current = await _staffRepository.GetStaffDetailAsync(request.TargetStaffId, cancellationToken);
            return current ?? throw new NotFoundException(nameof(Identity.Domain.Entities.Staff), request.TargetStaffId);
        }

        // ── 5. Guard: Last Admin Protection ─────────────────────────────────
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

        // ── 6. Update in Repository ─────────────────────────────────────────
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
