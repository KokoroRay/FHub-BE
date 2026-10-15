using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.SupportTickets;
using Governance.Application.Interfaces;
using MediatR;

namespace Governance.Application.Features.Queries.SupportTickets;

public class GetOwnSupportTicketsListQuery : IRequest<PagedResult<SupportTicketDto>>
{
    public long SubmitterUserId { get; set; }
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public string? Category { get; set; }
    public string? SearchTerm { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GetOwnSupportTicketsListQueryHandler : IRequestHandler<GetOwnSupportTicketsListQuery, PagedResult<SupportTicketDto>>
{
    private readonly ISupportTicketRepository _supportTicketRepository;
    private readonly IMapper _mapper;

    public GetOwnSupportTicketsListQueryHandler(ISupportTicketRepository supportTicketRepository, IMapper mapper)
    {
        _supportTicketRepository = supportTicketRepository;
        _mapper = mapper;
    }

    public async Task<PagedResult<SupportTicketDto>> Handle(GetOwnSupportTicketsListQuery request, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await _supportTicketRepository.GetPagedAsync(
            request.Status,
            request.Priority,
            request.Category,
            request.SubmitterUserId, // Guaranteed filtered to this student only
            null,
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            cancellationToken);

        var mappedItems = _mapper.Map<List<SupportTicketDto>>(items);

        return new PagedResult<SupportTicketDto>
        {
            Items = mappedItems,
            TotalCount = totalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize
        };
    }
}

