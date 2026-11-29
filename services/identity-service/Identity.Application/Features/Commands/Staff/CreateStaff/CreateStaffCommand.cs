using System;
using MediatR;
using Identity.Application.DTOs.Staff;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.Staff.CreateStaff;

// Lệnh tạo mới tài khoản nhân sự (Admin, Moderator, SchoolRepresentative) bởi Admin.
public record CreateStaffCommand(
    string Email,
    string? FullName = null,
    string? StaffCode = null,
    string? Role = null,
    string? Department = null,
    string? Campus = null,
    string? Password = null,
    long? AdminActorId = null
) : IRequest<StaffResultDto>;

// Handler kiểm tra trùng email toàn hệ thống, xác thực vai trò nhân sự, tạo bản ghi Staff và tài khoản quản trị liên quan.
public class CreateStaffCommandHandler : IRequestHandler<CreateStaffCommand, StaffResultDto>
{
    private readonly IStaffRepository _staffRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public CreateStaffCommandHandler(
        IStaffRepository staffRepository,
        IUserRepository userRepository,
        IPasswordHasher passwordHasher)
    {
        _staffRepository = staffRepository;
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<StaffResultDto> Handle(CreateStaffCommand request, CancellationToken cancellationToken)
    {
        // Bước 1: Kiểm tra định dạng email đầu vào
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
        {
            throw new IdentityValidationException(nameof(request.Email), "A valid email address is required.");
        }

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();

        // Bước 2: Đảm bảo email là duy nhất trên cả bảng Staff và bảng User
        var existingStaff = await _staffRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (existingStaff != null)
        {
            throw new ConflictException($"Staff with email '{request.Email}' already exists.");
        }

        var existingUser = await _userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (existingUser != null)
        {
            throw new ConflictException($"An account with email '{request.Email}' already exists in the system as a regular user.");
        }

        // Bước 3: Kiểm tra vai trò thuộc nhóm vai trò vận hành (Staff)
        var rawRole = !string.IsNullOrWhiteSpace(request.Role) ? request.Role : RoleConstants.SchoolRepresentative;
        var roleCode = RoleConstants.NormalizeRole(rawRole);

        if (string.IsNullOrWhiteSpace(roleCode) || !RoleConstants.IsStaffRole(roleCode))
        {
            throw new IdentityValidationException(
                nameof(request.Role),
                $"Role '{rawRole}' is not allowed for Staff. Only operational roles ({string.Join(", ", RoleConstants.StaffRoles)}) are permitted.");
        }

        var role = await _staffRepository.GetRoleByCodeAsync(roleCode, cancellationToken);
        if (role == null)
        {
            throw new NotFoundException(nameof(Role), roleCode);
        }

        // Bước 4: Xác định mã nhân sự (kiểm tra trùng hoặc tự sinh theo tiền tố vai trò)
        string staffCode;
        if (!string.IsNullOrWhiteSpace(request.StaffCode))
        {
            staffCode = request.StaffCode.Trim().ToUpperInvariant();
            var codeInUse = await _staffRepository.GetByStaffCodeAsync(staffCode, cancellationToken);
            if (codeInUse != null)
            {
                throw new ConflictException($"Staff code '{request.StaffCode}' is already in use.");
            }
        }
        else
        {
            var prefix = roleCode switch
            {
                RoleConstants.CommunityModerator => "MOD",
                RoleConstants.SchoolRepresentative => "REP",
                RoleConstants.Admin => "ADM",
                _ => "STF"
            };
            staffCode = $"{prefix}{Random.Shared.Next(1000, 9999)}";
        }

        // Bước 5: Băm mật khẩu (dùng mật khẩu mặc định nếu không truyền)
        var plainPassword = string.IsNullOrWhiteSpace(request.Password) ? "FHub@Staff2026!" : request.Password;
        var passwordHash = _passwordHasher.HashPassword(plainPassword);

        // Bước 6: Khởi tạo và lưu bản ghi Staff ở trạng thái ACTIVE & VERIFIED
        var now = DateTime.UtcNow;
        var staff = new Identity.Domain.Entities.Staff
        {
            RoleId = role.RoleId,
            Email = request.Email.Trim(),
            NormalizedEmail = normalizedEmail,
            PasswordHash = passwordHash,
            StaffCode = staffCode,
            AccountStatus = AccountStatusConstants.Active,
            VerificationStatus = VerificationStatusConstants.Verified,
            VerificationMethod = "ADMIN_CREATION",
            EmailVerifiedAt = now,
            VerifiedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _staffRepository.AddAsync(staff, cancellationToken);
        await _staffRepository.SaveChangesAsync(cancellationToken);

        // Bước 7: Đồng bộ tài khoản quản trị (Governance) nếu là Moderator hoặc Admin
        await _staffRepository.EnsureGovernanceAccountAsync(staff.StaffId, roleCode, cancellationToken);

        var displayName = !string.IsNullOrWhiteSpace(request.FullName)
            ? request.FullName.Trim()
            : System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(staff.Email.Split('@')[0].Replace('.', ' ').Replace('_', ' '));

        var department = !string.IsNullOrWhiteSpace(request.Department)
            ? request.Department.Trim()
            : roleCode switch
            {
                RoleConstants.Admin => "Trung tâm Phát triển CNTT",
                RoleConstants.CommunityModerator => "Ban Kiểm duyệt Nội dung",
                RoleConstants.SchoolRepresentative => "Phòng Quản lý Đào tạo",
                _ => "Phòng Công tác Sinh viên (IC-PDP)"
            };

        var campus = !string.IsNullOrWhiteSpace(request.Campus)
            ? request.Campus.Trim().ToUpperInvariant()
            : "HL";

        return new StaffResultDto
        {
            StaffId = staff.StaffId,
            Email = staff.Email,
            StaffCode = staff.StaffCode,
            FullName = displayName,
            Role = roleCode,
            Department = department,
            Campus = campus,
            AccountStatus = staff.AccountStatus,
            CreatedAt = staff.CreatedAt
        };
    }
}
