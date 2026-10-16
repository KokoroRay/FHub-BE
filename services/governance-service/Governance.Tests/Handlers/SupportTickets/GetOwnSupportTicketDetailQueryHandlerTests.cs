using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Governance.Application.Features.Queries.SupportTickets;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using Governance.Tests.Helpers;
using Moq;
using Xunit;

namespace Governance.Tests.Handlers.SupportTickets;

public class GetOwnSupportTicketDetailQueryHandlerTests
{
    private readonly Mock<ISupportTicketRepository> _repoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private GetOwnSupportTicketDetailQueryHandler CreateHandler()
        => new(_repoMock.Object, _mapper);

    [Fact]
    public async Task Handle_ThrowsNotFoundException_WhenTicketNotFound()
    {
        _repoMock.Setup(r => r.GetByIdWithDetailsForStudentAsync(99, 101, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SupportTicket?)null);

        var query = new GetOwnSupportTicketDetailQuery
        {
            SupportTicketId = 99,
            SubmitterUserId = 101
        };

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateHandler().Handle(query, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ReturnsTicketDetail_AndFiltersOutInternalNotes()
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Subject = "Vấn đề tài khoản",
            TicketNumber = "TK-01",
            Status = "OPEN",
            Messages = new List<SupportTicketMessage>
            {
                new()
                {
                    SupportTicketMessageId = 1,
                    SenderId = 101,
                    SenderType = "USER",
                    Body = "Em cần hỗ trợ",
                    IsInternalNote = false
                },
                new()
                {
                    SupportTicketMessageId = 2,
                    SenderId = 55,
                    SenderType = "STAFF",
                    Body = "Ghi chú nội bộ bí mật của staff",
                    IsInternalNote = true // INTERNAL NOTE
                },
                new()
                {
                    SupportTicketMessageId = 3,
                    SenderId = 55,
                    SenderType = "STAFF",
                    Body = "Chào em, trường đã kiểm tra và hỗ trợ nhé.",
                    IsInternalNote = false
                }
            }
        };

        _repoMock.Setup(r => r.GetByIdWithDetailsForStudentAsync(1, 101, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var query = new GetOwnSupportTicketDetailQuery
        {
            SupportTicketId = 1,
            SubmitterUserId = 101
        };

        var result = await CreateHandler().Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, result.SupportTicketId);
        // Crucial test: internal note message must be filtered out!
        Assert.Equal(2, result.Messages.Count);
        Assert.DoesNotContain(result.Messages, m => m.IsInternalNote);
        Assert.DoesNotContain(result.Messages, m => m.Body.Contains("bí mật"));
    }
}

