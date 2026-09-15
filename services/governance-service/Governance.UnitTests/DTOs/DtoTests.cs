using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;
using Governance.Application.DTOs;
using Governance.Application.DTOs.External;
using Governance.Application.DTOs.Health;
using Governance.Application.DTOs.SystemAlerts;
using Governance.Application.DTOs.UserManagement;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Features.Commands;
using Governance.Application.Features.Queries;
using Governance.Application.Validators;

namespace Governance.UnitTests.DTOs;

public class DtoTests
{
    [Fact]
    public void PagedResult_PaginationProperties_ShouldCalculateCorrectly()
    {
        var items = new List<string> { "a", "b", "c" };
        var paged = new PagedResult<string>(items, 25, 2, 10);

        paged.Items.Should().BeEquivalentTo(items);
        paged.TotalCount.Should().Be(25);
        paged.PageNumber.Should().Be(2);
        paged.PageSize.Should().Be(10);
        paged.TotalPages.Should().Be(3);
        paged.HasPreviousPage.Should().BeTrue();
        paged.HasNextPage.Should().BeTrue();

        var emptyPaged = new PagedResult<string>();
        emptyPaged.Items.Should().BeEmpty();
    }

    [Fact]
    public void DTOs_And_Queries_ShouldInstantiateProperly()
    {
        var gDto = new GovernanceDto { Id = Guid.NewGuid() };
        gDto.Id.Should().NotBeEmpty();

        var createGov = new CreateGovernanceCommand("test");
        createGov.Data.Should().Be("test");

        var getGov = new GetGovernanceQuery(gDto.Id);
        getGov.Id.Should().Be(gDto.Id);

        var govValidator = new CreateGovernanceValidator();
        govValidator.Should().NotBeNull();

        var userListDto = new UserAccountListDto
        {
            UserId = 1,
            Email = "student@fpt.edu.vn",
            FullName = "Nguyen Van A",
            DisplayName = "NVA",
            StudentCode = "SE180001",
            CampusId = 1,
            CampusName = "Da Nang",
            MajorId = 1,
            MajorName = "SE",
            Roles = new List<string> { "Student" },
            Status = "Active",
            KarmaScore = 100,
            HasActiveSanctions = true,
            ActiveSanctionType = "Mute",
            SanctionEndDate = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            LastLoginAt = DateTime.UtcNow
        };
        userListDto.UserId.Should().Be(1);
        userListDto.DisplayName.Should().Be("NVA");
        userListDto.CampusName.Should().Be("Da Nang");
        userListDto.MajorName.Should().Be("SE");

        var filterQuery = new UserFilterQuery
        {
            PageNumber = 1,
            PageSize = 10,
            Keyword = "keyword",
            CampusId = 1,
            MajorId = 2,
            RoleName = "Student",
            Status = "Active"
        };
        filterQuery.CampusId.Should().Be(1);
        filterQuery.MajorId.Should().Be(2);
        filterQuery.RoleName.Should().Be("Student");

        var serviceHealth = new ServiceHealthStatusDto
        {
            ServiceName = "Identity",
            Status = "Healthy",
            LatencyMs = 15,
            Details = "OK"
        };
        serviceHealth.ServiceName.Should().Be("Identity");

        var healthDash = new SystemHealthDashboardDto
        {
            OverallStatus = "Healthy",
            Environment = "Development",
            Uptime = TimeSpan.FromHours(10),
            ActiveSystemAlertsCount = 1,
            OpenSupportTicketsCount = 2,
            PendingVerificationsCount = 3,
            ActiveSanctionsCount = 4,
            PendingReportsCount = 0,
            Services = new List<ServiceHealthStatusDto> { serviceHealth }
        };
        healthDash.OverallStatus.Should().Be("Healthy");

        var wipeRes = new WipeUserDataResultDto
        {
            UserId = 1,
            IsWiped = true,
            WipedAt = DateTime.UtcNow,
            Message = "Wiped"
        };
        wipeRes.UserId.Should().Be(1);
    }
}
