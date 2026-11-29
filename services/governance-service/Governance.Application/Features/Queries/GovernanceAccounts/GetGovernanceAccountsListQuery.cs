using AutoMapper;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.Interfaces;
using MediatR;

namespace Governance.Application.Features.Queries.GovernanceAccounts;

// Truy vấn danh sách tài khoản quản trị có phân trang, hỗ trợ lọc theo vai trò và trạng thái hoạt động.
public sealed record GetGovernanceAccountsListQuery(
    string? GovernanceRole,
    bool? IsActive,
    int PageNumber,
    int PageSize) : IRequest<PagedResult<GovernanceAccountDto>>;

// Handler truy vấn danh sách tài khoản quản trị phân trang.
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
