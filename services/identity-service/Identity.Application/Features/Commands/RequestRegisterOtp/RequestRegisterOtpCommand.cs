using MediatR;
using Identity.Application.DTOs.Auth;
using Identity.Application.Interfaces;
using Identity.Application.Validators;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.RequestRegisterOtp;

public sealed record RequestRegisterOtpCommand(
    string Email,
    string? IpAddress = null
) : IRequest<RegisterOtpResponseDto>;

public sealed class RequestRegisterOtpCommandHandler : IRequestHandler<RequestRegisterOtpCommand, RegisterOtpResponseDto>
{
    private readonly IUserRepository _userRepository;
    private readonly ITwoFactorService _twoFactorService;
    private readonly IRegistrationOtpService _registrationOtpService;
    private readonly IEmailService _emailService;

    public RequestRegisterOtpCommandHandler(
        IUserRepository userRepository,
        ITwoFactorService twoFactorService,
        IRegistrationOtpService registrationOtpService,
        IEmailService emailService)
    {
        _userRepository = userRepository;
        _twoFactorService = twoFactorService;
        _registrationOtpService = registrationOtpService;
        _emailService = emailService;
    }

    public async Task<RegisterOtpResponseDto> Handle(RequestRegisterOtpCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new IdentityValidationException(nameof(request.Email), "Email is required.");
        }

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();

        if (!RegisterUserValidator.IsValidFptEmail(request.Email))
        {
            throw new IdentityValidationException(nameof(request.Email), "Chỉ cho phép đăng ký tài khoản bằng email FPT (@fpt.edu.vn, @fe.edu.vn) hoặc định dạng Gmail K19+ ([Ten].[MSSV]@gmail.com).");
        }

        // Check if user already exists with an active password
        var existingUser = await _userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (existingUser != null && !string.IsNullOrEmpty(existingUser.PasswordHash))
        {
            throw new ConflictException("Email này đã được đăng ký tài khoản trên hệ thống. Vui lòng quay lại đăng nhập hoặc dùng tính năng Quên mật khẩu.");
        }

        // Generate 6-digit numeric OTP
        var (plainOtp, otpHash) = _twoFactorService.GeneratePasswordResetOtp();

        // Store OTP with 10-minute validity
        _registrationOtpService.StoreOtp(normalizedEmail, plainOtp, otpHash, TimeSpan.FromMinutes(10));

        // Send registration OTP email
        await _emailService.SendRegistrationOtpEmailAsync(request.Email.Trim(), plainOtp, cancellationToken);

        return new RegisterOtpResponseDto
        {
            Email = request.Email.Trim(),
            Message = "Mã xác thực đăng ký đã được gửi đến email của bạn.",
            DevOtp = plainOtp
        };
    }
}
