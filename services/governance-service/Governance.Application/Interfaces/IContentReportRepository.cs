using System.Threading;
using System.Threading.Tasks;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Reports;
using Governance.Application.Features.Queries.Reports;
using Governance.Domain.Entities;

namespace Governance.Application.Interfaces;

// Giao diện repository quản lý báo cáo vi phạm nội dung và áp dụng xử lý kiểm duyệt.
public interface IContentReportRepository
{
    Task<ContentReport?> FindAsync(long id, CancellationToken ct = default);
    Task<ContentReport?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<ContentReportDetailDto?> GetDetailByIdAsync(long id, CancellationToken ct = default);
    Task<PagedResult<ContentReportDto>> ListAsync(GetReportsQuery query, CancellationToken ct = default);
    Task<bool> ApplyContentModerationActionAsync(string targetType, long targetId, string actionType, CancellationToken ct = default);
    Task AddAsync(ContentReport report, CancellationToken ct = default);
    Task UpdateAsync(ContentReport report, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
