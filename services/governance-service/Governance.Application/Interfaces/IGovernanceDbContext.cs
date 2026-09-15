using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Governance.Domain.Entities;

namespace Governance.Application.Interfaces;

public interface IGovernanceDbContext
{
    DbSet<SupportTicket> SupportTickets { get; }
    DbSet<TicketReply> TicketReplies { get; }
    DbSet<Report> Reports { get; }
    DbSet<ModerationRecord> ModerationRecords { get; }
    DbSet<UserSanction> UserSanctions { get; }
    DbSet<AccountVerificationRequest> AccountVerificationRequests { get; }
    DbSet<SystemAlert> SystemAlerts { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
