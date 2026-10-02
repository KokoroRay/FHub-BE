using AutoMapper;
using Governance.Application.DTOs.AuditLogs;
using Governance.Application.Interfaces;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Queries.AuditLogs;

/// <summary>
/// Query: Retrieve comprehensive details of a single audit log by its ID.
/// </summary>
public sealed record GetAuditLogDetailQuery(long Id) : IRequest<AuditLogDetailDto>;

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
