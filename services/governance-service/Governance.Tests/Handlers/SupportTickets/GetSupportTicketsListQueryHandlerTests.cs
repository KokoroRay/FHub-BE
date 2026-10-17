using AutoMapper;
using Governance.Application.Features.Queries.SupportTickets;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Tests.Helpers;
using Moq;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Governance.Tests.Handlers.SupportTickets;

public class GetSupportTicketsListQueryHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private GetSupportTicketsListQueryHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ReturnsPagedResult()
    {
        var tickets = new List<SupportTicket>
        {
            new SupportTicket { SupportTicketId = 1, Status = "OPEN" },
            new SupportTicket { SupportTicketId = 2, Status = "RESOLVED" }
        };

        _repoMock.Setup(r => r.GetPagedAsync(
                It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(),
                It.IsAny<long?>(), It.IsAny<long?>(),
                1, 10, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((tickets, 2));

        var query = new GetSupportTicketsListQuery { PageNumber = 1, PageSize = 10, SearchTerm = "PRN211" };
        var result = await CreateHandler().Handle(query, CancellationToken.None);

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal("OPEN", result.Items.First().Status);

        _repoMock.Verify(r => r.GetPagedAsync(
            null, null, null, null, null, 1, 10, "PRN211", It.IsAny<CancellationToken>()), Times.Once);
    }
}
