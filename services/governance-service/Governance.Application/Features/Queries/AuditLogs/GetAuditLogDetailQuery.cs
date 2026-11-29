using AutoMapper;
using Governance.Application.DTOs.AuditLogs;
using Governance.Application.Interfaces;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Queries.AuditLogs;

// Truy vấn lấy chi tiết một bản ghi nhật ký kiểm toán theo ID.
public sealed record GetAuditLogDetailQuery(long Id) : IRequest<AuditLogDetailDto>;

// Handler lấy chi tiết nhật ký kiểm toán kèm thông tin người thực hiện.
public sealed class GetAuditLogDetailHandler
    : IRequestHandler<GetAuditLogDetailQuery, AuditLogDetailDto>
{
    private readonly IAuditLogRepository _repository;
    private readonly IMapper _mapper;

    public GetAuditLogDetailHandler(IAuditLogRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<AuditLogDetailDto> Handle(
        GetAuditLogDetailQuery request,
        CancellationToken cancellationToken)
    {
        var auditLog = await _repository.GetByIdWithActorAsync(request.Id, cancellationToken)
            ?? throw new AuditLogNotFoundException(request.Id);

        return _mapper.Map<AuditLogDetailDto>(auditLog);
    }
}
