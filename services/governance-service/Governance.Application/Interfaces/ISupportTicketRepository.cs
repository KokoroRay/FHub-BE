using System.Collections.Generic;
using System.Threading.Tasks;
using Governance.Domain.Entities;

namespace Governance.Application.Interfaces;

public interface ISupportTicketRepository
{
    Task<SupportTicket?> GetByIdAsync(int id);
    Task<IEnumerable<SupportTicket>> GetAllAsync();
    Task AddAsync(SupportTicket ticket);
}
