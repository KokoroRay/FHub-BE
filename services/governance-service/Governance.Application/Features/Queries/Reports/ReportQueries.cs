using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Reports;
using MediatR;

namespace Governance.Application.Features.Queries.Reports;

public sealed record GetReportQuery(long UserId, long ReportId) : IRequest<ContentReportDetailDto>;

public sealed record GetReportsQuery(
    long UserId,
    string? Status = null,
    string? TargetType = null,
    string? ReasonCode = null,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<PagedResult<ContentReportDto>>;

