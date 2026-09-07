using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.UserAccess.Commands;

public record DetachInlinePolicyFromUserCommand(int UserId, int PolicyId) : IRequest<bool>;

public class DetachInlinePolicyFromUserCommandHandler : IRequestHandler<DetachInlinePolicyFromUserCommand, bool>
{
    private readonly IIdentityDbContext _context;

    public DetachInlinePolicyFromUserCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DetachInlinePolicyFromUserCommand command, CancellationToken cancellationToken)
    {
        var userPolicy = await _context.UserPolicies
            .FirstOrDefaultAsync(up => up.UserId == command.UserId && up.PolicyId == command.PolicyId, cancellationToken);

        if (userPolicy == null)
        {
            throw new NotFoundException($"Inline Policy with ID {command.PolicyId} is not attached to User with ID {command.UserId}.");
        }

        _context.UserPolicies.Remove(userPolicy);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
