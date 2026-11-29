using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Moderation;
using Governance.Application.Interfaces;
using Governance.Domain.Exceptions;

namespace Governance.Application.Features.Queries.Moderation;

// Truy vấn danh sách nội dung cộng đồng cần kiểm duyệt có phân trang và bộ lọc.
public sealed record GetCommunityContentListQuery(
    string? ContentType = null,
    string? Status = null,
    long? CourseNodeId = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20
) : IRequest<PagedResult<CommunityContentItemDto>>;

// Truy vấn chi tiết một nội dung cộng đồng kèm báo cáo liên quan và lịch sử kiểm duyệt.
public sealed record GetCommunityContentDetailQuery(
    string TargetType,
    long TargetId
) : IRequest<CommunityContentDetailDto>;

// Handler xử lý các truy vấn danh sách và chi tiết nội dung cộng đồng phục vụ kiểm duyệt.
public sealed class ModerationQueryHandlers :
    IRequestHandler<GetCommunityContentListQuery, PagedResult<CommunityContentItemDto>>,
    IRequestHandler<GetCommunityContentDetailQuery, CommunityContentDetailDto>
{
    private readonly ICommunityModerationRepository _moderationRepo;

    public ModerationQueryHandlers(ICommunityModerationRepository moderationRepo)
    {
        _moderationRepo = moderationRepo;
    }

    public async Task<PagedResult<CommunityContentItemDto>> Handle(GetCommunityContentListQuery request, CancellationToken ct)
    {
        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize is <= 0 or > 100 ? 20 : request.PageSize;

        return await _moderationRepo.GetContentListAsync(
            request.ContentType,
            request.Status,
            request.CourseNodeId,
            request.SearchTerm,
            pageNumber,
            pageSize,
            ct);
    }

    public async Task<CommunityContentDetailDto> Handle(GetCommunityContentDetailQuery request, CancellationToken ct)
    {
        if (request.TargetId <= 0)
        {
            throw new GovernanceException("VALIDATION_ERROR: TargetId must be a positive integer.");
        }

        var detail = await _moderationRepo.GetContentDetailAsync(request.TargetType, request.TargetId, ct);
        if (detail is null)
        {
            throw new NotFoundException(request.TargetType, request.TargetId);
        }

        return detail;
    }
}
