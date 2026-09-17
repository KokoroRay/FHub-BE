using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using Xunit;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Features.Verifications.Commands;
using Governance.Application.Features.Verifications.Queries;
using Governance.Application.Interfaces.Clients;
using Governance.Application.Interfaces.Messaging;
using Governance.Domain.Entities;
using Governance.Domain.Events;
using Governance.Domain.Exceptions;
using Governance.UnitTests.Helpers;

namespace Governance.UnitTests.Features;

public class VerificationFeatureTests
{
    private readonly Mock<IIdentityServiceClient> _identityClientMock = new();
    private readonly Mock<IKafkaEventProducer> _kafkaProducerMock = new();

    [Fact]
    public async Task GetVerificationRequests_ShouldReturnFilteredPagedResults()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();

        context.AccountVerificationRequests.AddRange(
            new AccountVerificationRequest
            {
                UserId = 101,
                FullName = "Nguyen Van Binh",
                PersonalEmail = "binh.alumni@gmail.com",
                StudentCode = "SE180101",
                TargetRole = "Role_Alumni",
                EvidenceUrl = "https://storage.fhub.vn/diploma101.jpg",
                Status = "Pending"
            },
            new AccountVerificationRequest
            {
                UserId = 102,
                FullName = "Tran Thi Cam",
                PersonalEmail = "cam.rep@fpt.edu.vn",
                StudentCode = "SE180102",
                TargetRole = "Role_School_Representative",
                EvidenceUrl = "https://storage.fhub.vn/badge102.jpg",
                Status = "Approved"
            }
        );
        await context.SaveChangesAsync();

        var handler = new GetVerificationRequestsQueryHandler(context);
        var query = new VerificationFilterQuery { Status = "Pending", PageNumber = 1, PageSize = 10 };

        // Act
        var result = await handler.Handle(new GetVerificationRequestsQuery(query), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TotalCount.Should().Be(1);
        result.Items.Should().HaveCount(1);
        result.Items[0].FullName.Should().Be("Nguyen Van Binh");
        result.Items[0].TargetRole.Should().Be("Role_Alumni");
        result.Items[0].Status.Should().Be("Pending");
    }

    [Theory]
    [InlineData("SE180101", "Role_Alumni", 1)]
    [InlineData("binh.alumni", null, 1)]
    [InlineData("NonExistent", null, 0)]
    public async Task GetVerificationRequests_WithFiltersAndKeywords_ShouldReturnCorrectCount(string keyword, string? targetRole, int expectedCount)
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();

        context.AccountVerificationRequests.Add(new AccountVerificationRequest
        {
            UserId = 101,
            FullName = "Nguyen Van Binh",
            PersonalEmail = "binh.alumni@gmail.com",
            StudentCode = "SE180101",
            TargetRole = "Role_Alumni",
            EvidenceUrl = "https://storage.fhub.vn/diploma101.jpg",
            Status = "Pending"
        });
        await context.SaveChangesAsync();

        var handler = new GetVerificationRequestsQueryHandler(context);
        var query = new VerificationFilterQuery
        {
            Keyword = keyword,
            TargetRole = targetRole,
            PageNumber = -1,
            PageSize = -10
        };

        // Act
        var result = await handler.Handle(new GetVerificationRequestsQuery(query), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TotalCount.Should().Be(expectedCount);
        result.PageNumber.Should().Be(1);
        result.PageSize.Should().Be(20);
    }

    [Fact]
    public async Task GetVerificationRequestById_WhenExists_ShouldReturnDetails()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var entity = new AccountVerificationRequest
        {
            UserId = 105,
            FullName = "Le Van Dat",
            PersonalEmail = "dat.alumni@gmail.com",
            TargetRole = "Role_Alumni",
            EvidenceUrl = "https://storage.fhub.vn/diploma105.jpg",
            Status = "Pending",
            Notes = "Graduated in 2021"
        };
        context.AccountVerificationRequests.Add(entity);
        await context.SaveChangesAsync();

        var handler = new GetVerificationRequestByIdQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetVerificationRequestByIdQuery(entity.VerificationRequestId), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be(105);
        result.FullName.Should().Be("Le Van Dat");
        result.EvidenceUrl.Should().Be("https://storage.fhub.vn/diploma105.jpg");
    }

    [Fact]
    public async Task GetVerificationRequestById_WhenNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var handler = new GetVerificationRequestByIdQueryHandler(context);

        // Act
        Func<Task> act = async () => await handler.Handle(new GetVerificationRequestByIdQuery(9999), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task ProcessVerification_WhenApprove_ShouldUpdateStatusAndAssignRole()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var entity = new AccountVerificationRequest
        {
            UserId = 110,
            FullName = "Hoang Minh",
            PersonalEmail = "minh.alumni@gmail.com",
            TargetRole = "Role_Alumni",
            EvidenceUrl = "https://storage.fhub.vn/diploma110.jpg",
            Status = "Pending"
        };
        context.AccountVerificationRequests.Add(entity);
        await context.SaveChangesAsync();

        _identityClientMock
            .Setup(c => c.AssignRoleAsync(110, "Role_Alumni", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ProcessVerificationRequestCommandHandler(context, _identityClientMock.Object, _kafkaProducerMock.Object);
        var request = new ProcessVerificationRequest
        {
            Action = "Approve",
            ReviewerNotes = "Diploma verified with university database"
        };

        // Act
        var result = await handler.Handle(new ProcessVerificationRequestCommand(entity.VerificationRequestId, 2, request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be("Approved");
        result.ReviewedByStaffId.Should().Be(2);
        result.ReviewerNotes.Should().Be("Diploma verified with university database");

        _identityClientMock.Verify(c => c.AssignRoleAsync(110, "Role_Alumni", It.IsAny<CancellationToken>()), Times.Once);
        _kafkaProducerMock.Verify(k => k.PublishAsync("governance.verification.processed", It.IsAny<AccountVerificationProcessedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessVerification_WhenReject_ShouldUpdateStatusToRejectedWithoutRoleAssignment()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var entity = new AccountVerificationRequest
        {
            UserId = 112,
            FullName = "Fake Student",
            TargetRole = "Role_Alumni",
            EvidenceUrl = "https://storage.fhub.vn/invalid.jpg",
            Status = "Pending"
        };
        context.AccountVerificationRequests.Add(entity);
        await context.SaveChangesAsync();

        var handler = new ProcessVerificationRequestCommandHandler(context, _identityClientMock.Object, _kafkaProducerMock.Object);
        var request = new ProcessVerificationRequest
        {
            Action = "Reject",
            ReviewerNotes = "Image is blurred and unreadable"
        };

        // Act
        var result = await handler.Handle(new ProcessVerificationRequestCommand(entity.VerificationRequestId, 2, request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be("Rejected");
        result.ReviewerNotes.Should().Be("Image is blurred and unreadable");

        _identityClientMock.Verify(c => c.AssignRoleAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessVerification_WhenNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var handler = new ProcessVerificationRequestCommandHandler(context, _identityClientMock.Object, _kafkaProducerMock.Object);
        var request = new ProcessVerificationRequest { Action = "Approve" };

        // Act
        Func<Task> act = async () => await handler.Handle(new ProcessVerificationRequestCommand(9999, 2, request), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task ProcessVerification_WhenAlreadyProcessed_ShouldThrowConflictException()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var entity = new AccountVerificationRequest
        {
            UserId = 115,
            FullName = "Already Done",
            TargetRole = "Role_Alumni",
            EvidenceUrl = "https://storage.fhub.vn/diploma.jpg",
            Status = "Approved"
        };
        context.AccountVerificationRequests.Add(entity);
        await context.SaveChangesAsync();

        var handler = new ProcessVerificationRequestCommandHandler(context, _identityClientMock.Object, _kafkaProducerMock.Object);
        var request = new ProcessVerificationRequest { Action = "Approve" };

        // Act
        Func<Task> act = async () => await handler.Handle(new ProcessVerificationRequestCommand(entity.VerificationRequestId, 2, request), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*already been processed*");
    }
}
