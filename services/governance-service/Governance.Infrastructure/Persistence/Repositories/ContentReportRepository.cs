using Governance.Application.DTOs.Reports;
using Governance.Application.Features.Queries.Reports;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Governance.Infrastructure.Persistence.Repositories;

public sealed class ContentReportRepository(GovernanceDbContext db) : IContentReportRepository
{
    public Task<ContentReport?> FindAsync(long id, CancellationToken ct = default)
        => db.ContentReports.AsNoTracking().FirstOrDefaultAsync(x => x.ContentReportId == id, ct);

    public Task<ContentReport?> GetByIdAsync(long id, CancellationToken ct = default)
        => db.ContentReports.FirstOrDefaultAsync(x => x.ContentReportId == id, ct);

    public async Task<ReportPage> ListAsync(GetReportsQuery query, CancellationToken ct = default)
    {
        var q = db.ContentReports.AsNoTracking();
        if (!string.IsNullOrEmpty(query.Status)) q = q.Where(x => x.Status == query.Status);
        if (!string.IsNullOrEmpty(query.TargetType)) q = q.Where(x => x.TargetType == query.TargetType);
        
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.SubmittedAt)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(r => new ContentReportDto(r.ContentReportId, r.ReporterUserId, r.ReviewerGovernanceAccountId,
                r.TargetType, r.TargetId, r.ReasonCode, r.Description, r.EvidenceUrl, r.Status,
                r.ResolutionNote, r.SubmittedAt, r.ReviewedAt))
            .ToArrayAsync(ct);
            
        return new ReportPage(items, total, query.PageNumber, query.PageSize);
    }

    public Task UpdateAsync(ContentReport report, CancellationToken ct = default)
    {
        db.ContentReports.Update(report);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
        => db.SaveChangesAsync(ct);
}
