using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.UserAccess.Commands;

public record DetachRoleFromUserCommand(int UserId, int RoleId) : IRequest<bool>;

public class DetachRoleFromUserCommandHandler : IRequestHandler<DetachRoleFromUserCommand, bool>
{
    private readonly IIdentityDbContext _context;

    public DetachRoleFromUserCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DetachRoleFromUserCommand command, CancellationToken cancellationToken)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.UserId == command.UserId, cancellationToken);

        if (user == null)
        {
            throw new NotFoundException("User", command.UserId);
        }

        var userRole = user.UserRoles.FirstOrDefault(ur => ur.RoleId == command.RoleId);

        if (userRole == null)
        {
            throw new NotFoundException($"Role with ID {command.RoleId} is not assigned to User with ID {command.UserId}.");
        }

        _context.UserRoles.Remove(userRole);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
