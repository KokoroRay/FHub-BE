using Microsoft.EntityFrameworkCore;
using Governance.Domain.Entities;
using Governance.Application.Interfaces;
using Governance.Infrastructure.Persistence.Context;
using Governance.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Governance.Tests.Repositories;

public class GovernanceRepositoriesTests
{
    private GovernanceDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<GovernanceDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new GovernanceDbContext(options);
    }

    [Fact]
    public async Task AuditLogRepository_CRUD_And_Query_Works()
    {
        using var context = CreateDbContext();
        var repo = new AuditLogRepository(context);

        var log = new AuditLog
        {
            AuditLogId = 1,
            ActionType = "DELETE",
            EntityType = "USER",
            EntityId = 123,
            GovernanceAccountId = 1,
            IpAddress = "127.0.0.1",
            CreatedAt = DateTime.UtcNow
        };

        await repo.AddAsync(log);
        await context.SaveChangesAsync();

        var (items, total) = await repo.GetPagedAsync(new AuditLogFilterParameters
        {
            ActionType = "DELETE",
            EntityType = "USER",
            PageNumber = 1,
            PageSize = 10
        });

        Assert.Equal(1, total);
        Assert.Single(items);
        Assert.Equal("DELETE", items[0].ActionType);

        var exportItems = await repo.GetForExportAsync(new AuditLogExportParameters());
        Assert.Single(exportItems);
    }

    [Fact]
    public async Task SupportTicketRepository_CRUD_And_Query_Works()
    {
        using var context = CreateDbContext();
        var repo = new SupportTicketRepository(context);

        var ticket = new SupportTicket
        {
            SupportTicketId = 1,
            SubmitterUserId = 10,
            TicketNumber = "TICK-001",
            Category = "ACADEMIC",
            Priority = "HIGH",
            Status = "OPEN",
            Subject = "Need help with course registration",
            Description = "Description here",
            CreatedAt = DateTime.UtcNow
        };

        await repo.AddAsync(ticket);
        await repo.SaveChangesAsync();

        var fetched = await repo.GetByIdAsync(1);
        Assert.NotNull(fetched);
        Assert.Equal("OPEN", fetched.Status);

        var (items, total) = await repo.GetPagedAsync("OPEN", "HIGH", "ACADEMIC", null, null, 1, 10);
        Assert.Equal(1, total);
        Assert.Single(items);

        var msg = new SupportTicketMessage
        {
            SupportTicketMessageId = 1,
            SupportTicketId = 1,
            SenderId = 10,
            SenderType = "STUDENT",
            Body = "Here is extra detail",
            SentAt = DateTime.UtcNow
        };

        await repo.AddMessageAsync(msg);
        await repo.SaveChangesAsync();

        var withDetails = await repo.GetByIdWithDetailsAsync(1);
        Assert.NotNull(withDetails);
        Assert.Single(withDetails.Messages);

        fetched.Status = "RESOLVED";
        await repo.SaveChangesAsync();

        var updated = await repo.GetByIdAsync(1);
        Assert.Equal("RESOLVED", updated!.Status);
    }

    [Fact]
    public async Task VerificationRequestRepository_And_GovernanceAccountRepository_Works()
    {
        using var context = CreateDbContext();
        var verRepo = new VerificationRequestRepository(context);
        var accRepo = new GovernanceAccountRepository(context);
        var actRepo = new GovernanceActionRepository(context);

        var account = new GovernanceAccount
        {
            GovernanceAccountId = 1,
            StaffId = 100,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.GovernanceAccounts.Add(account);
        await context.SaveChangesAsync();

        var fetchedAccount = await accRepo.GetByIdAsync(1);
        Assert.NotNull(fetchedAccount);

        var byStaff = await accRepo.GetByStaffIdAsync(100);
        Assert.NotNull(byStaff);

        var (accItems, accTotal) = await accRepo.GetPagedAsync(null, true, 1, 10);
        Assert.Equal(1, accTotal);
        Assert.Single(accItems);

        var req = new ManualVerificationRequest
        {
            ManualVerificationRequestId = 1,
            RequesterUserId = 10,
            StudentCode = "SE123456",
            EvidenceUrl = "https://example.com/front.jpg",
            Status = "PENDING",
            SubmittedAt = DateTime.UtcNow
        };

        await verRepo.AddAsync(req);
        await verRepo.SaveChangesAsync();

        var fetchedReq = await verRepo.GetByIdAsync(1);
        Assert.NotNull(fetchedReq);

        var pending = await verRepo.GetPendingByAccountIdAsync(10);
        Assert.NotNull(pending);

        var latest = await verRepo.GetLatestByUserIdAsync(10);
        Assert.NotNull(latest);

        var list = await verRepo.GetListAsync("PENDING", 1, 10);
        Assert.Single(list);

        var action = new GovernanceAction
        {
            GovernanceActionId = 1,
            PerformedByGovernanceAccountId = 1,
            ActionType = "APPROVE_VERIFICATION",
            TargetType = "VERIFICATION_REQUEST",
            TargetId = 1,
            CreatedAt = DateTime.UtcNow
        };

        await actRepo.AddAsync(action);
        await actRepo.SaveChangesAsync();

        var withDetails = await accRepo.GetByIdWithDetailsAsync(1);
        Assert.NotNull(withDetails);
        Assert.Single(withDetails.PerformedGovernanceActions);
    }
}
