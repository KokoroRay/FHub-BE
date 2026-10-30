using System.Text.RegularExpressions;
using FluentValidation;
using Identity.Application.Features.Commands.RegisterUser;

namespace Identity.Application.Validators;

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

    public static bool IsValidFptEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        var trimmed = email.Trim();

        // 1. Edu email: @fpt.edu.vn or @fe.edu.vn
        if (trimmed.EndsWith("@fpt.edu.vn", StringComparison.OrdinalIgnoreCase) ||
            trimmed.EndsWith("@fe.edu.vn", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // 2. K19+ Gmail format: [Name].[Campus][Major][Cohort>=19][4digits]@gmail.com
        // Campus letters: C (Can Tho), H (Ha Noi), S (HCM), D (Da Nang), Q (Quy Nhon)
        var match = K19EmailRegex().Match(trimmed);
        if (match.Success)
        {
            if (int.TryParse(match.Groups[4].Value, out var cohort) && cohort >= 19)
            {
                return true;
            }
        }

        return false;
    }

    [GeneratedRegex(@"^([A-Za-z0-9_-]+)\.([CHSDQchsdq])([A-Za-z])(\d{2})(\d{4})@gmail\.com$", RegexOptions.IgnoreCase)]
    private static partial Regex K19EmailRegex();
}
