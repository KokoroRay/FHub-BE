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

public class UpdateOwnSupportTicketStatusCommandHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private UpdateOwnSupportTicketStatusCommandHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ThrowsNotFoundException_WhenTicketNotFound()
    {
        _repoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SupportTicket?)null);

        var command = new UpdateOwnSupportTicketStatusCommand
        {
            SupportTicketId = 99,
            SubmitterUserId = 101,
            Status = "CLOSED"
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

        var command = new UpdateOwnSupportTicketStatusCommand
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "CLOSED"
        };

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsConflictException_WhenAlreadyInStatus()
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "CLOSED"
        };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var command = new UpdateOwnSupportTicketStatusCommand
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "CLOSED"
        };

        await Assert.ThrowsAsync<ConflictException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Theory]
    [InlineData("RESOLVED")]
    [InlineData("IN_PROGRESS")]
    [InlineData("WAITING")]
    public async Task Handle_ThrowsGovernanceValidationException_WhenStudentSelectsStaffStatus(string disallowedStatus)
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "OPEN"
        };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var command = new UpdateOwnSupportTicketStatusCommand
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = disallowedStatus
        };

        await Assert.ThrowsAsync<GovernanceValidationException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsConflictException_WhenReopeningTicketClosedMoreThan7DaysAgo()
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "CLOSED",
            ClosedAt = DateTime.UtcNow.AddDays(-10) // Closed 10 days ago
        };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var command = new UpdateOwnSupportTicketStatusCommand
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "OPEN"
        };

        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
        Assert.Contains("closed more than 7 days ago", ex.Message);
    }

    [Fact]
    public async Task Handle_ClosesTicketSuccessfully_WhenStudentRequestsClosed()
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "OPEN",
            ClosedAt = null
        };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var command = new UpdateOwnSupportTicketStatusCommand
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "CLOSED"
        };

        var result = await CreateHandler().Handle(command, CancellationToken.None);

        Assert.Equal("CLOSED", ticket.Status);
        Assert.NotNull(ticket.ClosedAt);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("CLOSED", result.Status);
    }

    [Fact]
    public async Task Handle_ReopensTicketSuccessfully_WhenWithin7Days()
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "CLOSED",
            ClosedAt = DateTime.UtcNow.AddDays(-2) // Closed 2 days ago
        };
        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var command = new UpdateOwnSupportTicketStatusCommand
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = "OPEN"
        };

        var result = await CreateHandler().Handle(command, CancellationToken.None);

        Assert.Equal("OPEN", ticket.Status);
        Assert.Null(ticket.ClosedAt);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("OPEN", result.Status);
    }
}

