using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Reports;
using MediatR;

namespace Governance.Application.Features.Queries.Reports;

// Truy vấn chi tiết một báo cáo nội dung theo ID.
public sealed record GetReportQuery(long UserId, long ReportId) : IRequest<ContentReportDetailDto>;

// Truy vấn danh sách báo cáo nội dung có lọc theo trạng thái, loại đối tượng, mã lý do và phân trang.
public sealed record GetReportsQuery(
    long UserId,
    string? Status = null,
    string? TargetType = null,
    string? ReasonCode = null,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<PagedResult<ContentReportDto>>;

