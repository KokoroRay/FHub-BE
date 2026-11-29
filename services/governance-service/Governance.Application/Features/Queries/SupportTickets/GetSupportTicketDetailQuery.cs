using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Governance.Application.Interfaces;
using Governance.Application.DTOs.SupportTickets;

namespace Governance.Application.Features.Queries.SupportTickets;

// Truy vấn chi tiết một phiếu hỗ trợ (dành cho nhân sự quản trị, gồm cả ghi chú nội bộ).
public class GetSupportTicketDetailQuery : IRequest<SupportTicketDetailDto>
{
    public long SupportTicketId { get; set; }
}

// Handler lấy thông tin chi tiết phiếu hỗ trợ theo ID cho nhân sự quản trị.
public class GetSupportTicketDetailQueryHandler : IRequestHandler<GetSupportTicketDetailQuery, SupportTicketDetailDto>
{
    private readonly ISupportTicketRepository _supportTicketRepository;
    private readonly AutoMapper.IMapper _mapper;

    public GetSupportTicketDetailQueryHandler(ISupportTicketRepository supportTicketRepository, AutoMapper.IMapper mapper)
    {
        _supportTicketRepository = supportTicketRepository;
        _mapper = mapper;
    }

    public async Task<SupportTicketDetailDto> Handle(GetSupportTicketDetailQuery request, CancellationToken cancellationToken)
    {
        var ticket = await _supportTicketRepository.GetByIdWithDetailsAsync(request.SupportTicketId, cancellationToken);
        if (ticket == null)
        {
            throw new Governance.Domain.Exceptions.NotFoundException("SupportTicket", request.SupportTicketId);
        }

        return _mapper.Map<SupportTicketDetailDto>(ticket);
    }
}
