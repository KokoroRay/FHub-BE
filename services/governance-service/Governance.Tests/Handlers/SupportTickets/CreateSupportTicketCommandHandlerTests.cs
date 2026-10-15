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

public class CreateSupportTicketCommandHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private CreateSupportTicketCommandHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ThrowsConflictException_WhenMaxActiveTicketsReached()
    {
        _repoMock.Setup(r => r.CountActiveBySubmitterIdAsync(101, It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        var command = new CreateSupportTicketCommand
        {
            SubmitterUserId = 101,
            Subject = "Test Subject",
            Category = "TECHNICAL",
            Description = "This is a detailed description of the issue."
        };

        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
        Assert.Contains("maximum allowed limit", ex.Message);
    }

    [Fact]
    public async Task Handle_ThrowsConflictException_WhenCooldownViolated()
    {
        _repoMock.Setup(r => r.CountActiveBySubmitterIdAsync(101, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _repoMock.Setup(r => r.GetLatestTicketCreationTimeAsync(101, It.IsAny<CancellationToken>()))
            .ReturnsAsync(DateTime.UtcNow.AddSeconds(-20)); // Created 20s ago, cooldown is 60s

        var command = new CreateSupportTicketCommand
        {
            SubmitterUserId = 101,
            Subject = "Test Subject",
            Category = "TECHNICAL",
            Description = "This is a detailed description of the issue."
        };

        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
        Assert.Contains("Please wait", ex.Message);
    }

    [Fact]
    public async Task Handle_CreatesTicketSuccessfully_WhenValid()
    {
        _repoMock.Setup(r => r.CountActiveBySubmitterIdAsync(101, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _repoMock.Setup(r => r.GetLatestTicketCreationTimeAsync(101, It.IsAny<CancellationToken>()))
            .ReturnsAsync((DateTime?)null);
        _repoMock.Setup(r => r.ExistsByTicketNumberAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var command = new CreateSupportTicketCommand
        {
            SubmitterUserId = 101,
            Subject = "Cần hỗ trợ học phí",
            Category = "ACCOUNT",
            Description = "Em nộp học phí nhưng hệ thống chưa ghi nhận sau 24h.",
            Priority = "NORMAL"
        };

        var result = await CreateHandler().Handle(command, CancellationToken.None);

        _repoMock.Verify(r => r.AddAsync(It.Is<SupportTicket>(t =>
            t.SubmitterUserId == 101 &&
            t.Status == "OPEN" &&
            t.Priority == "NORMAL" &&
            t.Category == "ACCOUNT" &&
            t.TicketNumber.StartsWith("TK-")), It.IsAny<CancellationToken>()), Times.Once);

        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

        Assert.NotNull(result);
        Assert.Equal("OPEN", result.Status);
        Assert.Equal(101, result.SubmitterUserId);
        Assert.StartsWith("TK-", result.TicketNumber);
    }
}

