using MediatR;
using Identity.Application.DTOs.Users;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.Users.CreateUser;

// Lệnh tạo mới tài khoản người dùng bởi Admin.
public record CreateUserCommand(
    string Email,
    string? FullName = null,
    string? StudentId = null,
    string? StudentCode = null,
    string? Role = null,
    string? Campus = null,
    string? Major = null,
    string? Password = null
) : IRequest<CreateUserResultDto>;

// Handler tạo tài khoản người dùng đã xác minh sẵn, gán vai trò và khởi tạo hồ sơ liên quan.
public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, CreateUserResultDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public CreateUserCommandHandler(IUserRepository userRepository, IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<CreateUserResultDto> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        // Kiểm tra email bắt buộc và chống trùng lặp
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new IdentityValidationException(nameof(request.Email), "Email is required.");
        }

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var existing = await _userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (existing != null)
        {
            throw new ConflictException($"User with email '{request.Email}' already exists.");
        }

        // Chuẩn hóa mã sinh viên, vai trò mặc định và băm mật khẩu
        var studentCode = request.StudentId ?? request.StudentCode;
        var roleCode = RoleConstants.NormalizeRole(request.Role ?? RoleConstants.Student);
        if (string.IsNullOrWhiteSpace(roleCode))
        {
            roleCode = RoleConstants.Student;
        }

        var plainPassword = string.IsNullOrWhiteSpace(request.Password) ? "FHub@123456" : request.Password;
        var passwordHash = _passwordHasher.HashPassword(plainPassword);

        // Khởi tạo và lưu bản ghi User ở trạng thái ACTIVE & VERIFIED
        var now = DateTime.UtcNow;
        var user = new User
        {
            Email = request.Email.Trim(),
            NormalizedEmail = normalizedEmail,
            PasswordHash = passwordHash,
            StudentCode = string.IsNullOrWhiteSpace(studentCode) ? null : studentCode.Trim(),
            AccountStatus = AccountStatusConstants.Active,
            VerificationStatus = "VERIFIED",
            VerificationMethod = "ADMIN_CREATION",
            EmailVerifiedAt = now,
            VerifiedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        // Gán vai trò và đảm bảo tài khoản quản trị/hồ sơ được đồng bộ
        await _userRepository.AssignRoleAsync(user.UserId, roleCode, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        await _userRepository.EnsureGovernanceAccountAsync(user.UserId, roleCode, cancellationToken);
        if (!string.IsNullOrWhiteSpace(request.FullName))
        {
            await _userRepository.EnsureProfileAsync(user.UserId, request.FullName.Trim(), cancellationToken);
        }

        return new CreateUserResultDto
        {
            UserId = user.UserId,
            Email = user.Email,
            StudentCode = user.StudentCode,
            Role = roleCode,
            AccountStatus = user.AccountStatus,
            CreatedAt = user.CreatedAt
        };
    }
}
