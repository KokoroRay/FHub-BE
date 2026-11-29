using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Governance.Application.DTOs.SupportTickets;
using Governance.Application.Interfaces;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Queries.SupportTickets;

// Truy vấn chi tiết một phiếu hỗ trợ thuộc sở hữu của chính người dùng.
public class GetOwnSupportTicketDetailQuery : IRequest<SupportTicketDetailDto>
{
    public long SupportTicketId { get; set; }
    public long SubmitterUserId { get; set; }
}

// Handler lấy chi tiết phiếu hỗ trợ của sinh viên và lọc bỏ hoàn toàn ghi chú nội bộ hoặc tin nhắn đã xóa.
public class GetOwnSupportTicketDetailQueryHandler : IRequestHandler<GetOwnSupportTicketDetailQuery, SupportTicketDetailDto>
{
    private readonly ISupportTicketRepository _supportTicketRepository;
    private readonly IMapper _mapper;

    public GetOwnSupportTicketDetailQueryHandler(ISupportTicketRepository supportTicketRepository, IMapper mapper)
    {
        _supportTicketRepository = supportTicketRepository;
        _mapper = mapper;
    }

    public async Task<SupportTicketDetailDto> Handle(GetOwnSupportTicketDetailQuery request, CancellationToken cancellationToken)
    {
        var ticket = await _supportTicketRepository.GetByIdWithDetailsForStudentAsync(
            request.SupportTicketId,
            request.SubmitterUserId,
            cancellationToken);

        if (ticket == null)
        {
            throw new NotFoundException("SupportTicket", request.SupportTicketId);
        }

        var dto = _mapper.Map<SupportTicketDetailDto>(ticket);

        // Bảo vệ nhiều lớp: đảm bảo không bao giờ rò rỉ ghi chú nội bộ hoặc tin nhắn đã xóa ra phía sinh viên
        if (dto.Messages != null)
        {
            dto.Messages = dto.Messages
                .Where(m => !m.IsInternalNote && m.DeletedAt == null)
                .ToList();
        }

        return dto;
    }
}

