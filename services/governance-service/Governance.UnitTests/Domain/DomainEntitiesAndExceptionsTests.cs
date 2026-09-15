using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;
using Governance.Domain.Entities;
using Governance.Domain.Enums;
using Governance.Domain.Events;
using Governance.Domain.Exceptions;
using Governance.Domain.ValueObjects;

namespace Governance.UnitTests.Domain;

public class DomainEntitiesAndExceptionsTests
{
    [Fact]
    public void ModerationRecord_Properties_ShouldBeAssignable()
    {
        var record = new ModerationRecord
        {
            ModerationRecordId = 1,
            TargetType = "User",
            TargetId = 10,
            ModeratorId = 2,
            ActionTaken = "MuteUser",
            Reason = "Spamming",
            Notes = "Sent 10 spam messages in 1 minute",
            SupportTicketId = 5,
            CreatedAt = DateTime.UtcNow
        };

        record.ModerationRecordId.Should().Be(1);
        record.TargetType.Should().Be("User");
        record.TargetId.Should().Be(10);
        record.ModeratorId.Should().Be(2);
        record.ActionTaken.Should().Be("MuteUser");
        record.Reason.Should().Be("Spamming");
        record.Notes.Should().Be("Sent 10 spam messages in 1 minute");
        record.SupportTicketId.Should().Be(5);
    }

    [Fact]
    public void Report_Properties_ShouldBeAssignable()
    {
        var now = DateTime.UtcNow;
        var report = new Report
        {
            ReportId = 1,
            ReporterId = 100,
            TargetType = "Post",
            TargetId = 50,
            ReasonCategory = "Harassment",
            Details = "Inappropriate harassment comments",
            Status = "PENDING",
            ReviewedById = 2,
            ReviewNote = "Post was removed",
            CreatedAt = now,
            ReviewedAt = now.AddHours(1),
            ModerationRecordId = 3,
            UpdatedAt = now
        };

        report.ReportId.Should().Be(1);
        report.ReporterId.Should().Be(100);
        report.TargetType.Should().Be("Post");
        report.TargetId.Should().Be(50);
        report.ReasonCategory.Should().Be("Harassment");
        report.Details.Should().Be("Inappropriate harassment comments");
        report.Status.Should().Be("PENDING");
        report.ReviewedById.Should().Be(2);
        report.ReviewNote.Should().Be("Post was removed");
        report.CreatedAt.Should().Be(now);
        report.ReviewedAt.Should().Be(now.AddHours(1));
        report.ModerationRecordId.Should().Be(3);
    }

    [Fact]
    public void SupportTicket_Properties_ShouldBeAssignable()
    {
        var now = DateTime.UtcNow;
        var ticket = new SupportTicket
        {
            SupportTicketId = 10,
            UserId = 50,
            Title = "Account recovery",
            Description = "Need password reset",
            Category = "Account",
            Status = "OPEN",
            Priority = "HIGH",
            AssignedStaffId = 2,
            CreatedAt = now,
            UpdatedAt = now,
            ResolvedAt = now.AddHours(5),
            ClosedAt = now.AddDays(1)
        };

        ticket.SupportTicketId.Should().Be(10);
        ticket.UserId.Should().Be(50);
        ticket.Title.Should().Be("Account recovery");
        ticket.Description.Should().Be("Need password reset");
        ticket.Category.Should().Be("Account");
        ticket.Status.Should().Be("OPEN");
        ticket.Priority.Should().Be("HIGH");
        ticket.AssignedStaffId.Should().Be(2);
        ticket.CreatedAt.Should().Be(now);
        ticket.UpdatedAt.Should().Be(now);
        ticket.ResolvedAt.Should().Be(now.AddHours(5));
        ticket.ClosedAt.Should().Be(now.AddDays(1));
    }

    [Fact]
    public void TicketReply_Properties_ShouldBeAssignable()
    {
        var now = DateTime.UtcNow;
        var reply = new TicketReply
        {
            TicketReplyId = 1,
            SupportTicketId = 10,
            SenderId = 2,
            Message = "Please submit your student card.",
            IsStaffReply = true,
            CreatedAt = now
        };

        reply.TicketReplyId.Should().Be(1);
        reply.SupportTicketId.Should().Be(10);
        reply.SenderId.Should().Be(2);
        reply.Message.Should().Be("Please submit your student card.");
        reply.IsStaffReply.Should().BeTrue();
        reply.CreatedAt.Should().Be(now);
    }

    [Fact]
    public void UserSanction_Properties_ShouldBeAssignable()
    {
        var now = DateTime.UtcNow;
        var sanction = new UserSanction
        {
            UserSanctionId = 1,
            UserId = 20,
            StaffId = 2,
            SanctionType = "Suspend",
            Reason = "Cheating",
            DurationDays = 7,
            ReportId = 1,
            IsActive = true,
            StartDate = now,
            EndDate = now.AddDays(7),
            RevokedAt = null,
            RevokedByStaffId = null,
            RevokeReason = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        sanction.UserSanctionId.Should().Be(1);
        sanction.UserId.Should().Be(20);
        sanction.StaffId.Should().Be(2);
        sanction.SanctionType.Should().Be("Suspend");
        sanction.Reason.Should().Be("Cheating");
        sanction.DurationDays.Should().Be(7);
        sanction.ReportId.Should().Be(1);
        sanction.IsActive.Should().BeTrue();
    }

    [Fact]
    public void SystemAlert_Properties_ShouldBeAssignable()
    {
        var alert = new SystemAlert
        {
            SystemAlertId = 1,
            Title = "Alert Title",
            Message = "Alert message",
            Severity = "Critical",
            BannerColor = "Red",
            TargetAudience = "All",
            IsActive = true,
            StartTime = DateTime.UtcNow,
            EndTime = DateTime.UtcNow.AddHours(2),
            CreatedByStaffId = 2,
            CreatedAt = DateTime.UtcNow
        };

        alert.SystemAlertId.Should().Be(1);
        alert.Title.Should().Be("Alert Title");
        alert.Message.Should().Be("Alert message");
        alert.Severity.Should().Be("Critical");
    }

    [Fact]
    public void AccountVerificationRequest_Properties_ShouldBeAssignable()
    {
        var req = new AccountVerificationRequest
        {
            VerificationRequestId = 1,
            UserId = 10,
            FullName = "Nguyen Van A",
            PersonalEmail = "nva@gmail.com",
            TargetRole = "Role_Alumni",
            EvidenceUrl = "https://fhub.vn/doc.png",
            Status = "Pending",
            Notes = "Note",
            ReviewedByStaffId = 2,
            ReviewerNotes = "Approved note",
            ReviewedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        req.VerificationRequestId.Should().Be(1);
        req.FullName.Should().Be("Nguyen Van A");
        req.Status.Should().Be("Pending");
    }

    [Theory]
    [InlineData("Info", true)]
    [InlineData("Warning", true)]
    [InlineData("Critical", true)]
    [InlineData("Maintenance", true)]
    [InlineData("Unknown", false)]
    [InlineData(null, false)]
    public void AlertSeverity_IsValid_ShouldReturnExpected(string? severity, bool expected)
    {
        AlertSeverity.IsValid(severity!).Should().Be(expected);
    }

    [Theory]
    [InlineData("Mute", true)]
    [InlineData("Suspend", true)]
    [InlineData("Warn", true)]
    [InlineData("Ban", false)]
    [InlineData("Kick", false)]
    [InlineData(null, false)]
    public void SanctionType_IsValid_ShouldReturnExpected(string? type, bool expected)
    {
        SanctionType.IsValid(type!).Should().Be(expected);
    }

    [Theory]
    [InlineData("Pending", true)]
    [InlineData("Approved", true)]
    [InlineData("Rejected", true)]
    [InlineData("Cancelled", false)]
    [InlineData("InvalidStatus", false)]
    [InlineData(null, false)]
    public void VerificationStatus_IsValid_ShouldReturnExpected(string? status, bool expected)
    {
        VerificationStatus.IsValid(status!).Should().Be(expected);
    }

    [Fact]
    public void DomainEvents_ShouldInstantiateProperly()
    {
        var vEvent = new AccountVerificationProcessedEvent
        {
            VerificationRequestId = 1,
            UserId = 10,
            TargetRole = "Role_Alumni",
            Status = "Approved",
            StaffId = 2,
            OccurredAt = DateTime.UtcNow
        };
        vEvent.VerificationRequestId.Should().Be(1);
        vEvent.Status.Should().Be("Approved");

        var wEvent = new AccountWipedEvent
        {
            UserId = 10,
            AdminId = 1,
            Reason = "GDPR",
            OccurredAt = DateTime.UtcNow
        };
        wEvent.UserId.Should().Be(10);
        wEvent.Reason.Should().Be("GDPR");

        var aEvent = new SystemAlertBroadcastedEvent
        {
            SystemAlertId = 1,
            Title = "Alert",
            Message = "Msg",
            Severity = "Info",
            BannerColor = "Blue",
            TargetAudience = "All",
            StartTime = DateTime.UtcNow,
            EndTime = DateTime.UtcNow.AddHours(1),
            OccurredAt = DateTime.UtcNow
        };
        aEvent.Title.Should().Be("Alert");

        var sApplied = new UserSanctionAppliedEvent
        {
            UserSanctionId = 1,
            UserId = 10,
            StaffId = 2,
            SanctionType = "Mute",
            Reason = "Toxic",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(1),
            OccurredAt = DateTime.UtcNow
        };
        sApplied.SanctionType.Should().Be("Mute");

        var sRevoked = new UserSanctionRevokedEvent
        {
            UserSanctionId = 1,
            UserId = 10,
            StaffId = 2,
            RevokeReason = "Appealed",
            OccurredAt = DateTime.UtcNow
        };
        sRevoked.RevokeReason.Should().Be("Appealed");

        var gEvent = new GovernanceCreatedEvent(Guid.NewGuid());
        gEvent.Id.Should().NotBeEmpty();
    }

    [Fact]
    public void Exceptions_ShouldInstantiateWithMessages()
    {
        var badReq = new BadRequestException("Bad request");
        badReq.Message.Should().Be("Bad request");

        var conf = new ConflictException("Conflict");
        conf.Message.Should().Be("Conflict");

        var forb = new ForbiddenException("Forbidden");
        forb.Message.Should().Be("Forbidden");

        var nf1 = new NotFoundException("Not found");
        nf1.Message.Should().Be("Not found");

        var nf2 = new NotFoundException("User", 123);
        nf2.Message.Should().Contain("User").And.Contain("123");

        var govEx = new GovernanceException("Gov exception");
        govEx.Message.Should().Be("Gov exception");

        var valEx1 = new AppValidationException();
        valEx1.Errors.Should().BeEmpty();

        var errors = new Dictionary<string, string[]>
        {
            { "Field", new[] { "Error message" } }
        };
        var valEx2 = new AppValidationException(errors);
        valEx2.Errors.Should().ContainKey("Field");
    }

    [Fact]
    public void GovernanceValueObject_ShouldInstantiate()
    {
        var vo = new GovernanceValueObject("Sample");
        vo.Value.Should().Be("Sample");
    }
}
