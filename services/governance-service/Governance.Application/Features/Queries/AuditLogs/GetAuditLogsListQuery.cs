using AutoMapper;
using Governance.Application.DTOs.AuditLogs;
using Governance.Application.DTOs.Common;
using Governance.Application.Interfaces;
using MediatR;

namespace Governance.Application.Features.Queries.AuditLogs;

// Truy vấn danh sách nhật ký kiểm toán có phân trang và lọc đa trường.
public sealed record GetAuditLogsListQuery(
    string? ActionType = null,
    string? EntityType = null,
    long? ActorAccountId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<PagedResult<AuditLogDto>>;

// Handler truy vấn danh sách nhật ký kiểm toán phân trang.
public sealed class GetAuditLogsListHandler
    : IRequestHandler<GetAuditLogsListQuery, PagedResult<AuditLogDto>>
{
    private readonly IAuditLogRepository _repository;
    private readonly IMapper _mapper;

    public GetAuditLogsListHandler(IAuditLogRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<PagedResult<AuditLogDto>> Handle(
        GetAuditLogsListQuery request,
        CancellationToken cancellationToken)
    {
        var parameters = new AuditLogFilterParameters(
            request.ActionType,
            request.EntityType,
            request.ActorAccountId,
            request.FromUtc,
            request.ToUtc,
            request.SearchTerm,
            request.PageNumber,
            request.PageSize);

        var (items, totalCount) = await _repository.GetPagedAsync(parameters, cancellationToken);
        var dtos = _mapper.Map<IReadOnlyList<AuditLogDto>>(items);
        return PagedResult<AuditLogDto>.Create(dtos, totalCount, request.PageNumber, request.PageSize);
    }
}
