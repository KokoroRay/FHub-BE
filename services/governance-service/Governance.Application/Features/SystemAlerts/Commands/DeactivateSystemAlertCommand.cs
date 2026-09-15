using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Governance.Application.Interfaces;
using Governance.Domain.Exceptions;

namespace Governance.Application.Features.SystemAlerts.Commands;

public record DeactivateSystemAlertCommand(int SystemAlertId) : IRequest<bool>;

public class DeactivateSystemAlertCommandHandler : IRequestHandler<DeactivateSystemAlertCommand, bool>
{
    private readonly IGovernanceDbContext _context;

    public DeactivateSystemAlertCommandHandler(IGovernanceDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeactivateSystemAlertCommand command, CancellationToken cancellationToken)
    {
        var alert = await _context.SystemAlerts
            .FirstOrDefaultAsync(a => a.SystemAlertId == command.SystemAlertId, cancellationToken);

        if (alert == null)
        {
            throw new NotFoundException("SystemAlert", command.SystemAlertId);
        }

        alert.IsActive = false;
        alert.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
