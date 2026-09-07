using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Policies.Commands;

public record DeletePolicyCommand(int PolicyId) : IRequest<bool>;

public class DeletePolicyCommandHandler : IRequestHandler<DeletePolicyCommand, bool>
{
    private readonly IIdentityDbContext _context;

    public DeletePolicyCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeletePolicyCommand command, CancellationToken cancellationToken)
    {
        var policy = await _context.Policies
            .Include(p => p.RolePolicies)
            .Include(p => p.UserPolicies)
            .FirstOrDefaultAsync(p => p.PolicyId == command.PolicyId, cancellationToken);

        if (policy == null)
        {
            throw new NotFoundException("Policy", command.PolicyId);
        }

        var roleCount = policy.RolePolicies.Count;
        var userCount = policy.UserPolicies.Count;

        if (roleCount > 0 || userCount > 0)
        {
            throw new ConflictException(
                $"Cannot delete policy '{policy.PolicyName}' because it is currently attached to {roleCount} role(s) and {userCount} user(s). Please detach it before deletion.");
        }

        _context.Policies.Remove(policy);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
