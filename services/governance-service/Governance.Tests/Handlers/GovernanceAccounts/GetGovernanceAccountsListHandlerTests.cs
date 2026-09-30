using AutoMapper;
using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.Features.Queries.GovernanceAccounts;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using Governance.Tests.Helpers;
using Moq;

namespace Governance.Tests.Handlers.GovernanceAccounts;

public sealed class GetGovernanceAccountsListHandlerTests
{
    private readonly Mock<IGovernanceAccountRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private GetGovernanceAccountsListHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ReturnsPagedResult_WhenAccountsExist()
    {
        // Arrange
        var accounts = new List<GovernanceAccount>
        {
            new() { GovernanceAccountId = 1, UserId = 10, GovernanceRole = "USER", IsActive = true },
            new() { GovernanceAccountId = 2, UserId = 11, GovernanceRole = "ADMIN", IsActive = true }
        };
        _repoMock.Setup(r => r.GetPagedAsync(null, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((accounts, 2));

        var handler = CreateHandler();
        var query = new GetGovernanceAccountsListQuery(null, null, 1, 20);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(20, result.PageSize);
    }

    [Fact]
    public async Task Handle_ReturnsEmptyResult_WhenNoAccountsExist()
    {
        _repoMock.Setup(r => r.GetPagedAsync(null, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<GovernanceAccount>(), 0));

        var result = await CreateHandler().Handle(
            new GetGovernanceAccountsListQuery(null, null, 1, 20),
            CancellationToken.None);

        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Handle_FiltersByRole_WhenRoleProvided()
    {
        var accounts = new List<GovernanceAccount>
        {
            new() { GovernanceAccountId = 1, UserId = 10, GovernanceRole = "ADMIN", IsActive = true }
        };
        _repoMock.Setup(r => r.GetPagedAsync("ADMIN", null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((accounts, 1));

        var result = await CreateHandler().Handle(
            new GetGovernanceAccountsListQuery("ADMIN", null, 1, 20),
            CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.All(result.Items, dto => Assert.Equal("ADMIN", dto.GovernanceRole));
    }

    [Fact]
    public async Task Handle_FiltersByIsActive_WhenFlagProvided()
    {
        _repoMock.Setup(r => r.GetPagedAsync(null, false, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<GovernanceAccount>(), 0));

        var result = await CreateHandler().Handle(
            new GetGovernanceAccountsListQuery(null, false, 1, 20),
            CancellationToken.None);

        Assert.Equal(0, result.TotalCount);
    }
}
