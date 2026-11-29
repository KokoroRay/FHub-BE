using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Governance.Application.Interfaces;
using Governance.Application.DTOs.SupportTickets;

namespace Governance.Application.Features.Queries.SupportTickets;

// Truy vấn danh sách phiếu hỗ trợ toàn hệ thống có bộ lọc và phân trang cho nhân sự quản trị.
public class GetSupportTicketsListQuery : IRequest<(IReadOnlyList<SupportTicketDto> Items, int TotalCount)>
{
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public string? Category { get; set; }
    public string? SearchTerm { get; set; }
    public long? SubmitterAccountId { get; set; }
    public long? HandlerAccountId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

// Handler truy vấn danh sách phiếu hỗ trợ phân trang cho màn hình quản trị.
public class GetSupportTicketsListQueryHandler : IRequestHandler<GetSupportTicketsListQuery, (IReadOnlyList<SupportTicketDto> Items, int TotalCount)>
{
    private readonly ISupportTicketRepository _supportTicketRepository;
    private readonly AutoMapper.IMapper _mapper;

    public GetSupportTicketsListQueryHandler(ISupportTicketRepository supportTicketRepository, AutoMapper.IMapper mapper)
    {
        _supportTicketRepository = supportTicketRepository;
        _mapper = mapper;
    }

    public async Task<(IReadOnlyList<SupportTicketDto> Items, int TotalCount)> Handle(GetSupportTicketsListQuery request, CancellationToken cancellationToken)
    {
        var result = await _supportTicketRepository.GetPagedAsync(
            request.Status,
            request.Priority,
            request.Category,
            request.SubmitterAccountId,
            request.HandlerAccountId,
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            cancellationToken);

        var mappedItems = _mapper.Map<IReadOnlyList<SupportTicketDto>>(result.Items);

        return (mappedItems, result.TotalCount);
    }
}
