using AutoMapper;
using Governance.Application.Features.Queries.SupportTickets;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Tests.Helpers;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Governance.Tests.Handlers.SupportTickets;

public class GetSupportTicketDetailQueryHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private GetSupportTicketDetailQueryHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ReturnsDetail_WhenTicketExists()
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            Subject = "Test Issue",
            Messages = new List<SupportTicketMessage>()
        };

        _repoMock.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var result = await CreateHandler().Handle(
            new GetSupportTicketDetailQuery { SupportTicketId = 1 },
            CancellationToken.None);

        Assert.Equal(1, result.SupportTicketId);
        Assert.Equal("Test Issue", result.Subject);
        Assert.Empty(result.Messages);
    }

    [Fact]
    public async Task Handle_ThrowsException_WhenTicketMissing()
    {
        _repoMock.Setup(r => r.GetByIdWithDetailsAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SupportTicket?)null);

        await Assert.ThrowsAsync<Governance.Domain.Exceptions.NotFoundException>(
            () => CreateHandler().Handle(
                new GetSupportTicketDetailQuery { SupportTicketId = 99 },
                CancellationToken.None));
    }
}
