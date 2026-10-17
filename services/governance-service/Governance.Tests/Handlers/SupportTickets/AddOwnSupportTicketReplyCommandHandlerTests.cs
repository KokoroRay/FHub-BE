using System;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Governance.Application.Features.Commands.SupportTickets;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using Governance.Tests.Helpers;
using Moq;
using Xunit;

namespace Governance.Tests.Handlers.SupportTickets;

public class AddOwnSupportTicketReplyCommandHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private AddOwnSupportTicketReplyCommandHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ThrowsNotFoundException_WhenTicketNotFound()
    {
        _repoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SupportTicket?)null);

        var command = new AddOwnSupportTicketReplyCommand
        {
            SupportTicketId = 99,
            SubmitterUserId = 101,
            Body = "Some reply"
        };

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsNotFoundException_WhenTicketBelongsToAnotherStudent()
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            SubmitterUserId = 999, // Another student
            Status = "OPEN"
        };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var command = new AddOwnSupportTicketReplyCommand
        {
            SupportTicketId = 1,
            SubmitterUserId = 101, // Caller
            Body = "Unauthorized attempt to reply"
        };

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsConflictException_WhenTicketIsClosed()
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "CLOSED"
        };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var command = new AddOwnSupportTicketReplyCommand
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Body = "Reply to closed ticket"
        };

        await Assert.ThrowsAsync<ConflictException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsConflictException_WhenDuplicateReplyDetected()
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "OPEN"
        };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);
        _repoMock.Setup(r => r.HasDuplicateRecentReplyAsync(1, 101, "Same body", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new AddOwnSupportTicketReplyCommand
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Body = "Same body"
        };

        await Assert.ThrowsAsync<ConflictException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_AddsReplySuccessfully_AndTransitionsWaitingToInProgress()
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "WAITING" // Ticket was waiting for student's input
        };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);
        _repoMock.Setup(r => r.HasDuplicateRecentReplyAsync(1, 101, "Here is more info", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var command = new AddOwnSupportTicketReplyCommand
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Body = "Here is more info",
            AttachmentUrl = "https://example.com/log.txt"
        };

        var result = await CreateHandler().Handle(command, CancellationToken.None);

        _repoMock.Verify(r => r.AddMessageAsync(It.Is<SupportTicketMessage>(m =>
            m.SupportTicketId == 1 &&
            m.SenderId == 101 &&
            m.SenderType == "USER" &&
            m.IsInternalNote == false &&
            m.Body == "Here is more info"), It.IsAny<CancellationToken>()), Times.Once);

        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

        Assert.Equal("IN_PROGRESS", ticket.Status);
        Assert.NotNull(result);
        Assert.Equal("Here is more info", result.Body);
        Assert.Equal("USER", result.SenderType);
        Assert.False(result.IsInternalNote);
    }
}

