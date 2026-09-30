using AutoMapper;
using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.Interfaces;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Queries.GovernanceAccounts;

/// <summary>
/// Query: Get detailed view of a single governance account,
/// including its action history and verification requests.
/// </summary>
public sealed record GetGovernanceAccountByIdQuery(long Id) : IRequest<GovernanceAccountDetailDto>;

public sealed class GetGovernanceAccountByIdHandler
    : IRequestHandler<GetGovernanceAccountByIdQuery, GovernanceAccountDetailDto>
{
    private readonly IGovernanceAccountRepository _repository;
    private readonly IMapper _mapper;

    public GetGovernanceAccountByIdHandler(IGovernanceAccountRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<GovernanceAccountDetailDto> Handle(
        GetGovernanceAccountByIdQuery request,
        CancellationToken cancellationToken)
    {
        var account = await _repository.GetByIdWithDetailsAsync(request.Id, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.Id);

        return _mapper.Map<GovernanceAccountDetailDto>(account);
    }
}
