using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.RolePolicies.Commands;

public record DetachPolicyFromRoleCommand(int RoleId, int PolicyId) : IRequest<bool>;

public class DetachPolicyFromRoleCommandHandler : IRequestHandler<DetachPolicyFromRoleCommand, bool>
{
    private readonly IIdentityDbContext _context;

    public DetachPolicyFromRoleCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DetachPolicyFromRoleCommand command, CancellationToken cancellationToken)
    {
        var rolePolicy = await _context.RolePolicies
            .FirstOrDefaultAsync(rp => rp.RoleId == command.RoleId && rp.PolicyId == command.PolicyId, cancellationToken);

        if (rolePolicy == null)
        {
            throw new NotFoundException($"Policy with ID {command.PolicyId} is not attached to Role with ID {command.RoleId}.");
        }

        _context.RolePolicies.Remove(rolePolicy);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
