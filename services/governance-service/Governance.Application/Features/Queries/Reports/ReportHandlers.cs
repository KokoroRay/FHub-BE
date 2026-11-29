using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Reports;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Queries.Reports;

// Handler xử lý các truy vấn lấy chi tiết và danh sách phân trang báo cáo nội dung.
public sealed class ReportHandlers(IContentReportRepository repository) :
    IRequestHandler<GetReportQuery, ContentReportDetailDto>,
    IRequestHandler<GetReportsQuery, PagedResult<ContentReportDto>>
{
    public async Task<ContentReportDetailDto> Handle(GetReportQuery request, CancellationToken ct)
    {
        var detail = await repository.GetDetailByIdAsync(request.ReportId, ct);
        if (detail is null)
        {
            throw new NotFoundException(nameof(ContentReport), request.ReportId);
        }
        return detail;
    }

    public Task<PagedResult<ContentReportDto>> Handle(GetReportsQuery request, CancellationToken ct)
        => repository.ListAsync(request, ct);
}
