using AutoMapper;
using Governance.Application.Features.Commands.SupportTickets;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Tests.Helpers;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Governance.Tests.Handlers.SupportTickets;

public class UpdateSupportTicketStatusCommandHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private UpdateSupportTicketStatusCommandHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ThrowsException_WhenTicketNotFound()
    {
        _repoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SupportTicket?)null);

        await Assert.ThrowsAsync<Governance.Domain.Exceptions.NotFoundException>(
            () => CreateHandler().Handle(
                new UpdateSupportTicketStatusCommand { SupportTicketId = 99 },
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsConflictException_WhenStatusIsSameAsCurrent()
    {
        var ticket = new SupportTicket { SupportTicketId = 1, Status = "OPEN" };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var command = new UpdateSupportTicketStatusCommand
        {
            SupportTicketId = 1,
            Status = "OPEN",
            HandlerAccountId = 2
        };

        await Assert.ThrowsAsync<Governance.Domain.Exceptions.ConflictException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_UpdatesStatusAndSetsResolvedAt_WhenResolved()
    {
        var ticket = new SupportTicket { SupportTicketId = 1, Status = "OPEN", ResolvedAt = null };
        
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var command = new UpdateSupportTicketStatusCommand
        {
            SupportTicketId = 1,
            Status = "RESOLVED",
            HandlerAccountId = 2
        };

        var result = await CreateHandler().Handle(command, CancellationToken.None);

        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("RESOLVED", ticket.Status);
        Assert.NotNull(ticket.ResolvedAt);
        Assert.Equal(2, ticket.HandlerAccountId);
        Assert.Equal("RESOLVED", result.Status);
    }

    [Fact]
    public async Task Handle_UpdatesStatusAndSetsClosedAt_WhenClosed()
    {
        var ticket = new SupportTicket { SupportTicketId = 1, Status = "IN_PROGRESS", ClosedAt = null };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var command = new UpdateSupportTicketStatusCommand
        {
            SupportTicketId = 1,
            Status = "CLOSED",
            HandlerAccountId = 2
        };

        var result = await CreateHandler().Handle(command, CancellationToken.None);

        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("CLOSED", ticket.Status);
        Assert.NotNull(ticket.ClosedAt);
        Assert.NotNull(ticket.ResolvedAt);
        Assert.Equal("CLOSED", result.Status);
    }

    [Fact]
    public async Task Handle_ResetsTimestamps_WhenReopenedFromResolved()
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            Status = "RESOLVED",
            ResolvedAt = DateTime.UtcNow,
            ClosedAt = DateTime.UtcNow
        };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var command = new UpdateSupportTicketStatusCommand
        {
            SupportTicketId = 1,
            Status = "IN_PROGRESS",
            HandlerAccountId = 2
        };

        var result = await CreateHandler().Handle(command, CancellationToken.None);

        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("IN_PROGRESS", ticket.Status);
        Assert.Null(ticket.ResolvedAt);
        Assert.Null(ticket.ClosedAt);
    }
}
