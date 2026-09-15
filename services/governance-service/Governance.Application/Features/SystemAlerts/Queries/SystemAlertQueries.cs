using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Governance.Application.DTOs;
using Governance.Application.DTOs.SystemAlerts;
using Governance.Application.Interfaces;

namespace Governance.Application.Features.SystemAlerts.Queries;

public record GetSystemAlertsQuery(int PageNumber = 1, int PageSize = 20) : IRequest<PagedResult<SystemAlertDto>>;

public class GetSystemAlertsQueryHandler : IRequestHandler<GetSystemAlertsQuery, PagedResult<SystemAlertDto>>
{
    private readonly IGovernanceDbContext _context;

    public GetSystemAlertsQueryHandler(IGovernanceDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<SystemAlertDto>> Handle(GetSystemAlertsQuery request, CancellationToken cancellationToken)
    {
        var totalCount = await _context.SystemAlerts.CountAsync(cancellationToken);

        var pageNumber = request.PageNumber > 0 ? request.PageNumber : 1;
        var pageSize = request.PageSize > 0 ? request.PageSize : 20;

        var items = await _context.SystemAlerts
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new SystemAlertDto
            {
                SystemAlertId = a.SystemAlertId,
                Title = a.Title,
                Message = a.Message,
                Severity = a.Severity,
                BannerColor = a.BannerColor,
                TargetAudience = a.TargetAudience,
                IsActive = a.IsActive,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                CreatedByStaffId = a.CreatedByStaffId,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<SystemAlertDto>(items, totalCount, pageNumber, pageSize);
    }
}

public record GetActiveSystemAlertsQuery : IRequest<List<SystemAlertDto>>;

public class GetActiveSystemAlertsQueryHandler : IRequestHandler<GetActiveSystemAlertsQuery, List<SystemAlertDto>>
{
    private readonly IGovernanceDbContext _context;

    public GetActiveSystemAlertsQueryHandler(IGovernanceDbContext context)
    {
        _context = context;
    }

    public async Task<List<SystemAlertDto>> Handle(GetActiveSystemAlertsQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        return await _context.SystemAlerts
            .AsNoTracking()
            .Where(a => a.IsActive && a.StartTime <= now && (a.EndTime == null || a.EndTime > now))
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new SystemAlertDto
            {
                SystemAlertId = a.SystemAlertId,
                Title = a.Title,
                Message = a.Message,
                Severity = a.Severity,
                BannerColor = a.BannerColor,
                TargetAudience = a.TargetAudience,
                IsActive = a.IsActive,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                CreatedByStaffId = a.CreatedByStaffId,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }
}
