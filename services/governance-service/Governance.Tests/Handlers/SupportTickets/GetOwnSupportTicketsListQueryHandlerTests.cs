using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Governance.Application.Features.Queries.SupportTickets;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Tests.Helpers;
using Moq;
using Xunit;

namespace Governance.Tests.Handlers.SupportTickets;

public class GetOwnSupportTicketsListQueryHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private GetOwnSupportTicketsListQueryHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ReturnsPagedResult_FilteredByStudentUserId()
    {
        var items = new List<SupportTicket>
        {
            new() { SupportTicketId = 1, SubmitterUserId = 101, Subject = "Ticket 1", TicketNumber = "TK-01", Status = "OPEN" },
            new() { SupportTicketId = 2, SubmitterUserId = 101, Subject = "Ticket 2", TicketNumber = "TK-02", Status = "CLOSED" }
        };

        _repoMock.Setup(r => r.GetPagedAsync(
                "OPEN",
                null,
                null,
                101,
                null,
                1,
                20,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, 2));

        var query = new GetOwnSupportTicketsListQuery
        {
            SubmitterUserId = 101,
            Status = "OPEN",
            PageNumber = 1,
            PageSize = 20
        };

        var result = await CreateHandler().Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(20, result.PageSize);
    }
}

