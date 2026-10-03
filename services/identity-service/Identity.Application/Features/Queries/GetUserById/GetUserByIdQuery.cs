using MediatR;
using Identity.Application.DTOs.Users;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Queries.GetUserById;

public record GetUserByIdQuery(long UserId) : IRequest<UserSummaryDto>;

public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserSummaryDto>
{
    private readonly IUserRepository _userRepository;

    public GetUserByIdQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserSummaryDto> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        if (request.UserId <= 0)
        {
            throw new IdentityValidationException(nameof(request.UserId), "User ID must be greater than 0.");
        }

        var (items, _) = await _userRepository.GetUsersPagedAsync(
            search: null,
            role: null,
            campus: null,
            status: null,
            isActive: null,
            pageNumber: 1,
            pageSize: 1,
            cancellationToken: cancellationToken
        );

        var user = items.FirstOrDefault(u => u.UserId == request.UserId);
        if (user == null)
        {
            var dbUser = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
            if (dbUser == null)
            {
                throw new NotFoundException(nameof(User), request.UserId);
            }

            var roles = await _userRepository.GetRolesByUserIdAsync(dbUser.UserId, cancellationToken);
            var primaryRole = roles.FirstOrDefault() ?? "Student";
            return new UserSummaryDto
            {
                UserId = dbUser.UserId,
                Email = dbUser.Email,
                FullName = primaryRole.Equals("Admin", StringComparison.OrdinalIgnoreCase) ? "System Administrator" : dbUser.Email.Split('@')[0],
                StudentCode = dbUser.StudentCode,
                Role = primaryRole,
                Roles = roles,
                Campus = "HL",
                Major = "Software Engineering",
                AccountStatus = dbUser.AccountStatus,
                VerificationStatus = dbUser.VerificationStatus,
                IsActive = dbUser.AccountStatus == "ACTIVE",
                Karma = 0,
                CreatedAt = dbUser.CreatedAt,
                LastLoginAt = dbUser.LastLoginAt
            };
        }

        return user;
    }
}
