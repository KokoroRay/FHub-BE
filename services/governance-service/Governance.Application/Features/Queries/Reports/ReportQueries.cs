using Governance.Application.DTOs.Reports;
using MediatR;

namespace Governance.Application.Features.Queries.Reports;

public sealed record GetReportQuery(long UserId, long ReportId) : IRequest<ContentReportDto>;

public sealed record GetReportsQuery(
    long UserId,
    string? Status,
    string? TargetType,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<ReportPage>;
