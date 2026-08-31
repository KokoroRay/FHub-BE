using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;

namespace Governance.Infrastructure.Persistence.Repositories;

public class SupportTicketRepository : ISupportTicketRepository
{
    private readonly GovernanceDbContext _context;

    public SupportTicketRepository(GovernanceDbContext context)
    {
        _context = context;
    }

    public async Task<SupportTicket?> GetByIdAsync(int id)
    {
        return await _context.SupportTickets.FirstOrDefaultAsync(t => t.SupportTicketId == id);
    }

    public async Task<IEnumerable<SupportTicket>> GetAllAsync()
    {
        return await _context.SupportTickets.ToListAsync();
    }

    public async Task AddAsync(SupportTicket ticket)
    {
        await _context.SupportTickets.AddAsync(ticket);
        await _context.SaveChangesAsync();
    }
}
