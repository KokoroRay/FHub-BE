using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Governance.Application.DTOs.UserManagement;
using Governance.Application.Interfaces;
using Governance.Application.Interfaces.Clients;
using Governance.Domain.Exceptions;

namespace Governance.Application.Features.UserManagement.Queries;

public record GetUserAccountDetailQuery(int UserId) : IRequest<UserAccountDetailDto>;

public class GetUserAccountDetailQueryHandler : IRequestHandler<GetUserAccountDetailQuery, UserAccountDetailDto>
{
    private readonly IIdentityServiceClient _identityClient;
    private readonly IProfileServiceClient _profileClient;
    private readonly IGovernanceDbContext _context;

    public GetUserAccountDetailQueryHandler(
        IIdentityServiceClient identityClient,
        IProfileServiceClient profileClient,
        IGovernanceDbContext context)
    {
        _identityClient = identityClient;
        _profileClient = profileClient;
        _context = context;
    }

    public async Task<UserAccountDetailDto> Handle(GetUserAccountDetailQuery request, CancellationToken cancellationToken)
    {
        // 1. Fetch user identity information from Identity Service
        var identityUser = await _identityClient.GetUserByIdAsync(request.UserId, cancellationToken);
        if (identityUser == null)
        {
            throw new NotFoundException("User", request.UserId);
        }

        // 2. Fetch profile information from Profile Service (with graceful fallback if not found)
        var profile = await _profileClient.GetProfileByUserIdAsync(request.UserId, cancellationToken);

        // 3. Query all sanctions for this user from Governance database
        var allSanctions = await _context.UserSanctions
            .Where(s => s.UserId == request.UserId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var activeSanctions = allSanctions
            .Where(s => s.IsActive && (s.EndDate == null || s.EndDate > now))
            .Select(s => new UserSanctionDto
            {
                UserSanctionId = s.UserSanctionId,
                UserId = s.UserId,
                StaffId = s.StaffId,
                SanctionType = s.SanctionType,
                Reason = s.Reason,
                DurationDays = s.DurationDays,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                IsActive = s.IsActive,
                ReportId = s.ReportId,
                RevokedAt = s.RevokedAt,
                RevokedByStaffId = s.RevokedByStaffId,
                RevokeReason = s.RevokeReason,
                CreatedAt = s.CreatedAt
            }).ToList();

        var sanctionHistory = allSanctions
            .Where(s => !s.IsActive || (s.EndDate != null && s.EndDate <= now))
            .Select(s => new UserSanctionDto
            {
                UserSanctionId = s.UserSanctionId,
                UserId = s.UserId,
                StaffId = s.StaffId,
                SanctionType = s.SanctionType,
                Reason = s.Reason,
                DurationDays = s.DurationDays,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                IsActive = false,
                ReportId = s.ReportId,
                RevokedAt = s.RevokedAt,
                RevokedByStaffId = s.RevokedByStaffId,
                RevokeReason = s.RevokeReason,
                CreatedAt = s.CreatedAt
            }).ToList();

        // 4. Query reports against this user
        var reports = await _context.Reports
            .Where(r => r.TargetType == "User" && r.TargetId == request.UserId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(20)
            .Select(r => new ReportSummaryDto
            {
                ReportId = r.ReportId,
                ReporterId = r.ReporterId,
                ContentType = r.TargetType,
                ContentId = r.TargetId,
                Reason = r.ReasonCategory,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            }).ToListAsync(cancellationToken);

        var reportsCount = await _context.Reports.CountAsync(r => r.TargetType == "User" && r.TargetId == request.UserId, cancellationToken);

        // 5. Query moderation records
        var reportIds = reports.Select(r => (int?)r.ReportId).ToList();
        var moderationRecords = await _context.ModerationRecords
            .Where(m => (m.TargetType == "User" && m.TargetId == request.UserId) || m.Reports.Any(r => reportIds.Contains(r.ReportId)))
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new ModerationRecordDto
            {
                ModerationRecordId = m.ModerationRecordId,
                ReportId = m.Reports.Select(r => r.ReportId).FirstOrDefault(),
                ModeratorId = m.ModeratorId,
                Action = m.ActionTaken,
                Reason = m.Reason,
                CreatedAt = m.CreatedAt
            }).ToListAsync(cancellationToken);

        // 6. Aggregate into UserAccountDetailDto
        var effectiveStatus = identityUser.Status;
        if (activeSanctions.Any(s => s.SanctionType == "Suspend"))
            effectiveStatus = "Suspended";
        else if (activeSanctions.Any(s => s.SanctionType == "Mute"))
            effectiveStatus = "Muted";

        return new UserAccountDetailDto
        {
            UserId = identityUser.UserId,
            Email = identityUser.Email,
            FullName = identityUser.FullName,
            DisplayName = profile?.DisplayName ?? identityUser.FullName,
            StudentCode = profile?.StudentCode,
            AvatarUrl = profile?.AvatarUrl,
            Bio = profile?.Bio,
            CampusId = profile?.CampusId,
            CampusName = profile?.CampusName,
            MajorId = profile?.MajorId,
            MajorName = profile?.MajorName,
            EnrollmentYear = profile?.EnrollmentYear,
            GraduationYear = profile?.GraduationYear,
            Status = effectiveStatus,
            EmailVerified = identityUser.EmailVerified,
            CreatedAt = identityUser.CreatedAt,
            LastLoginAt = identityUser.LastLoginAt,
            KarmaScore = profile?.KarmaScore ?? 0,
            Roles = identityUser.Roles != null && identityUser.Roles.Count > 0 ? identityUser.Roles : (identityUser.RoleName != null ? new List<string> { identityUser.RoleName } : new List<string>()),
            Permissions = identityUser.Permissions ?? new List<string>(),
            ActiveSanctions = activeSanctions,
            SanctionHistory = sanctionHistory,
            ReportsAgainstUserCount = reportsCount,
            ReportsAgainstUser = reports,
            ModerationRecords = moderationRecords
        };
    }
}
