using Governance.Application.DTOs.Reports;
using Governance.Application.Features.Queries.Reports;
using Governance.Domain.Entities;

namespace Governance.Application.Interfaces;

public interface IContentReportRepository
{
    Task<ContentReport?> FindAsync(long id, CancellationToken ct = default);
    Task<ReportPage> ListAsync(GetReportsQuery query, CancellationToken ct = default);
}
