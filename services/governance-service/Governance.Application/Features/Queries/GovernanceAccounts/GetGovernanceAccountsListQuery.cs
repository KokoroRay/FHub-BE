using AutoMapper;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.Interfaces;
using MediatR;

namespace Governance.Application.Features.Queries.GovernanceAccounts;

/// <summary>
/// Query: Get paginated list of governance accounts.
/// Supports filtering by role and active status.
/// </summary>
public sealed record GetGovernanceAccountsListQuery(
    string? GovernanceRole,
    bool? IsActive,
    int PageNumber,
    int PageSize) : IRequest<PagedResult<GovernanceAccountDto>>;

public sealed class GetGovernanceAccountsListHandler
    : IRequestHandler<GetGovernanceAccountsListQuery, PagedResult<GovernanceAccountDto>>
{
    private readonly IGovernanceAccountRepository _repository;
    private readonly IMapper _mapper;

    public GetGovernanceAccountsListHandler(IGovernanceAccountRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<PagedResult<GovernanceAccountDto>> Handle(
        GetGovernanceAccountsListQuery request,
        CancellationToken cancellationToken)
    {
        var (items, totalCount) = await _repository.GetPagedAsync(
            request.GovernanceRole,
            request.IsActive,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var dtos = _mapper.Map<IReadOnlyList<GovernanceAccountDto>>(items);
        return PagedResult<GovernanceAccountDto>.Create(dtos, totalCount, request.PageNumber, request.PageSize);
    }
}
