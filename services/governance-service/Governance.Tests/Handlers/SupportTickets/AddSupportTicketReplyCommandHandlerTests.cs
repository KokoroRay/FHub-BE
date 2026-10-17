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

public class AddSupportTicketReplyCommandHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private AddSupportTicketReplyCommandHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ThrowsException_WhenTicketNotFound()
    {
        _repoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SupportTicket?)null);

        await Assert.ThrowsAsync<Governance.Domain.Exceptions.NotFoundException>(
            () => CreateHandler().Handle(
                new AddSupportTicketReplyCommand { SupportTicketId = 99 },
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsConflictException_WhenTicketIsClosed()
    {
        var ticket = new SupportTicket { SupportTicketId = 1, Status = "CLOSED" };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var command = new AddSupportTicketReplyCommand
        {
            SupportTicketId = 1,
            SenderAccountId = 2,
            Body = "Reply to closed ticket"
        };

        await Assert.ThrowsAsync<Governance.Domain.Exceptions.ConflictException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsConflictException_WhenDuplicateReplyDetected()
    {
        var ticket = new SupportTicket { SupportTicketId = 1, Status = "OPEN" };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);
        _repoMock.Setup(r => r.HasDuplicateRecentReplyAsync(1, 2, "Duplicate content", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new AddSupportTicketReplyCommand
        {
            SupportTicketId = 1,
            SenderAccountId = 2,
            Body = "Duplicate content"
        };

        await Assert.ThrowsAsync<Governance.Domain.Exceptions.ConflictException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_AddsMessageAndUpdatesTicket_WhenSuccessful()
    {
        var ticket = new SupportTicket { SupportTicketId = 1, Status = "OPEN", UpdatedAt = DateTime.MinValue };
        
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);
        _repoMock.Setup(r => r.HasDuplicateRecentReplyAsync(1, 2, "Test Reply", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var command = new AddSupportTicketReplyCommand
        {
            SupportTicketId = 1,
            SenderAccountId = 2,
            Body = "Test Reply",
            IsInternalNote = true
        };

        var result = await CreateHandler().Handle(command, CancellationToken.None);

        _repoMock.Verify(r => r.AddMessageAsync(It.Is<SupportTicketMessage>(m => m.Body == "Test Reply" && m.IsInternalNote == true && m.SenderType == "STAFF"), It.IsAny<CancellationToken>()), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(ticket.UpdatedAt > DateTime.MinValue);
        Assert.Equal("IN_PROGRESS", ticket.Status);
        Assert.Equal(2, ticket.HandlerAccountId);
        Assert.Equal("Test Reply", result.Body);
    }
}
