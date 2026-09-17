using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using Xunit;
using Governance.Application.DTOs.SystemAlerts;
using Governance.Application.Features.SystemAlerts.Commands;
using Governance.Application.Features.SystemAlerts.Queries;
using Governance.Application.Interfaces.Messaging;
using Governance.Domain.Entities;
using Governance.Domain.Events;
using Governance.Domain.Exceptions;
using Governance.UnitTests.Helpers;

namespace Governance.UnitTests.Features;

public class SystemAlertsFeatureTests
{
    private readonly Mock<IKafkaEventProducer> _kafkaProducerMock = new();

    [Fact]
    public async Task CreateSystemAlert_ShouldPersistAndPublishToKafka()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var handler = new CreateSystemAlertCommandHandler(context, _kafkaProducerMock.Object);
        var staffId = 2;

        var request = new CreateSystemAlertRequest
        {
            Title = "Scheduled Server Maintenance",
            Message = "The system will be under maintenance from 02:00 to 04:00 AM.",
            Severity = "Maintenance",
            BannerColor = "Orange",
            TargetAudience = "All",
            StartTime = DateTime.UtcNow,
            EndTime = DateTime.UtcNow.AddHours(4)
        };

        // Act
        var result = await handler.Handle(new CreateSystemAlertCommand(staffId, request), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("Scheduled Server Maintenance");
        result.Severity.Should().Be("Maintenance");
        result.IsActive.Should().BeTrue();

        _kafkaProducerMock.Verify(k => k.PublishAsync("governance.system-alert.broadcasted", It.IsAny<SystemAlertBroadcastedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetActiveSystemAlerts_ShouldReturnOnlyCurrentlyActiveAlerts()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var now = DateTime.UtcNow;

        context.SystemAlerts.AddRange(
            new SystemAlert
            {
                Title = "Active Alert",
                Message = "Current active message",
                Severity = "Warning",
                BannerColor = "Yellow",
                IsActive = true,
                StartTime = now.AddHours(-1),
                EndTime = now.AddHours(2)
            },
            new SystemAlert
            {
                Title = "Expired Alert",
                Message = "Past message",
                Severity = "Info",
                BannerColor = "Blue",
                IsActive = true,
                StartTime = now.AddHours(-5),
                EndTime = now.AddHours(-1)
            },
            new SystemAlert
            {
                Title = "Deactivated Alert",
                Message = "Disabled message",
                Severity = "Critical",
                BannerColor = "Red",
                IsActive = false,
                StartTime = now.AddHours(-1),
                EndTime = now.AddHours(2)
            }
        );
        await context.SaveChangesAsync();

        var handler = new GetActiveSystemAlertsQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetActiveSystemAlertsQuery(), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Active Alert");
    }

    [Fact]
    public async Task GetSystemAlerts_ShouldReturnPagedAlerts()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        context.SystemAlerts.AddRange(
            new SystemAlert { Title = "Alert 1", Message = "Msg 1", Severity = "Info", IsActive = true, CreatedAt = DateTime.UtcNow.AddMinutes(-10) },
            new SystemAlert { Title = "Alert 2", Message = "Msg 2", Severity = "Warning", IsActive = true, CreatedAt = DateTime.UtcNow.AddMinutes(-5) }
        );
        await context.SaveChangesAsync();

        var handler = new GetSystemAlertsQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetSystemAlertsQuery(1, 10), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TotalCount.Should().Be(2);
        result.Items.Should().HaveCount(2);
        result.Items[0].Title.Should().Be("Alert 2"); // Descending order
    }

    [Fact]
    public async Task GetSystemAlerts_WithInvalidPagination_ShouldDefaultGracefully()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        context.SystemAlerts.Add(new SystemAlert { Title = "Alert Default", Message = "Msg", Severity = "Info", IsActive = true });
        await context.SaveChangesAsync();

        var handler = new GetSystemAlertsQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetSystemAlertsQuery(-1, -5), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.PageNumber.Should().Be(1);
        result.PageSize.Should().Be(20);
        result.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task DeactivateSystemAlert_WhenExists_ShouldSetIsActiveToFalse()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var alert = new SystemAlert
        {
            Title = "Alert to Deactivate",
            Message = "Deactivate me",
            IsActive = true
        };
        context.SystemAlerts.Add(alert);
        await context.SaveChangesAsync();

        var handler = new DeactivateSystemAlertCommandHandler(context);

        // Act
        var result = await handler.Handle(new DeactivateSystemAlertCommand(alert.SystemAlertId), CancellationToken.None);

        // Assert
        result.Should().BeTrue();

        var updated = await context.SystemAlerts.FindAsync(alert.SystemAlertId);
        updated!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task DeactivateSystemAlert_WhenNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var handler = new DeactivateSystemAlertCommandHandler(context);

        // Act
        Func<Task> act = async () => await handler.Handle(new DeactivateSystemAlertCommand(9999), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
