using Governance.Application.DTOs.Reports;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Queries.Reports;

public sealed class ReportHandlers(IContentReportRepository repository) :
    IRequestHandler<GetReportQuery, ContentReportDto>,
    IRequestHandler<GetReportsQuery, ReportPage>
{
    public async Task<ContentReportDto> Handle(GetReportQuery request, CancellationToken ct)
    {
        var report = await repository.FindAsync(request.ReportId, ct);
        if (report is null) throw new NotFoundException(nameof(ContentReport), request.ReportId);
        return Map(report);
    }

    public Task<ReportPage> Handle(GetReportsQuery request, CancellationToken ct) => repository.ListAsync(request, ct);

    private static ContentReportDto Map(ContentReport r) => new(
        r.ContentReportId, r.ReporterAccountId, r.ReviewerAccountId, r.TargetType,
        r.TargetId, r.ReasonCode, r.Description, r.EvidenceUrl, r.Status, r.ResolutionNote,
        r.SubmittedAt, r.ReviewedAt);
}
