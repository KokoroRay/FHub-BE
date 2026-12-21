using System.Text.RegularExpressions;
using FluentValidation;
using Identity.Application.Features.Commands.Auth.RegisterUser;

namespace Identity.Application.Validators;

// Validator kiểm tra thông tin đăng ký tài khoản (email FPT/K19+, mật khẩu, họ tên).
public sealed partial class RegisterUserValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.")
            .Must(IsValidFptEmail).WithMessage("Chỉ cho phép đăng ký tài khoản bằng email FPT (@fpt.edu.vn, @fe.edu.vn) hoặc định dạng Gmail K19+ ([Ten].[MSSV]@gmail.com).")
            .MaximumLength(255).WithMessage("Email must not exceed 255 characters.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(6).WithMessage("Password must be at least 6 characters.")
            .MaximumLength(128).WithMessage("Password must not exceed 128 characters.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(150).WithMessage("Full name must not exceed 150 characters.");
    }

    // Kiểm tra email có thuộc hệ thống FPT (@fpt.edu.vn, @fe.edu.vn hoặc Gmail sinh viên K19+).
    public static (bool IsValid, string? ErrorMessage) ValidateFptEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return (false, "Vui lòng nhập địa chỉ email hợp lệ.");
        }

        var trimmed = email.Trim();

        // 1. Email trường: @fpt.edu.vn hoặc @fe.edu.vn (K18 trở về trước hoặc Cán bộ/Giảng viên/Alumni)
        if (trimmed.EndsWith("@fpt.edu.vn", StringComparison.OrdinalIgnoreCase) ||
            trimmed.EndsWith("@fe.edu.vn", StringComparison.OrdinalIgnoreCase))
        {
            return (true, null);
        }

        // 2. Định dạng Gmail K19+: [Tên].[CơSở][Ngành][Khóa>=19][4ChữSố]@gmail.com
        // Mã cơ sở: C (Cần Thơ), H (Hà Nội), S (TP.HCM), D (Đà Nẵng), Q (Quy Nhơn)
        var match = K19EmailRegex().Match(trimmed);
        if (match.Success)
        {
            if (int.TryParse(match.Groups[4].Value, out var cohort))
            {
                if (cohort >= 19)
                {
                    return (true, null);
                }

                return (false, $"Khóa K{cohort} (trước K19) bắt buộc phải sử dụng email trường định dạng @fpt.edu.vn theo quy định.");
            }
        }

        if (trimmed.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Sinh viên từ K19 trở đi dùng Gmail theo định dạng chuẩn của trường: [Tên][HọLót].[MãSV]@gmail.com (Ví dụ: TanLT.CE190370@gmail.com).");
        }

        return (false, "Email không thuộc hệ thống FPT. Vui lòng dùng email @fpt.edu.vn (K18 trở về trước) hoặc mẫu [Ten][HoLot].[MSSV]@gmail.com (K19 trở đi).");
    }

    // Trả về true nếu email hợp lệ theo quy định FPT.
    public static bool IsValidFptEmail(string? email) => ValidateFptEmail(email).IsValid;

    [GeneratedRegex(@"^([A-Za-z0-9_-]+)\.([CHSDQchsdq])([A-Za-z])(\d{2})(\d{4})@gmail\.com$", RegexOptions.IgnoreCase)]
    private static partial Regex K19EmailRegex();
}
