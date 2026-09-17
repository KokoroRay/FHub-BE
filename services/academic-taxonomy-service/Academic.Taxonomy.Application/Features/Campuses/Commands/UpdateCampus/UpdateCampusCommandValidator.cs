using FluentValidation;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;

/// <summary>
/// Validates UpdateCampusCommand input trước khi đến Handler.
/// Áp dụng các ràng buộc đúng với DB schema và yêu cầu vận hành thực tế.
/// </summary>
public class UpdateCampusCommandValidator : AbstractValidator<UpdateCampusCommand>
{
    public UpdateCampusCommandValidator()
    {
        // CampusId: Phải là số nguyên dương hợp lệ
        RuleFor(x => x.CampusId)
            .GreaterThan(0).WithMessage("Campus ID must be a positive integer.");

        // CampusCode:
        //   - Bắt buộc (NOT NULL UNIQUE trong DB)
        //   - Tối đa 20 ký tự (VARCHAR(20))
        //   - Chỉ chấp nhận chữ và số (alphanumeric), không có ký tự đặc biệt
        RuleFor(x => x.CampusCode)
            .NotEmpty().WithMessage("Campus code is required.")
            .MaximumLength(20).WithMessage("Campus code must not exceed 20 characters.")
            .Matches(@"^[A-Za-z0-9]+$").WithMessage("Campus code must contain only letters and digits (no spaces or special characters).");

        // CampusName:
        //   - Bắt buộc (NOT NULL trong DB)
        //   - Tối đa 150 ký tự (VARCHAR(150))
        //   - Không chấp nhận chuỗi chỉ toàn khoảng trắng
        RuleFor(x => x.CampusName)
            .NotEmpty().WithMessage("Campus name is required.")
            .MaximumLength(150).WithMessage("Campus name must not exceed 150 characters.")
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Campus name must not be whitespace only.");

        // Address:
        //   - Không bắt buộc (NULL trong DB)
        //   - Tối đa 300 ký tự (VARCHAR(300)) nếu được cung cấp
        RuleFor(x => x.Address)
            .MaximumLength(300).WithMessage("Address must not exceed 300 characters.")
            .When(x => !string.IsNullOrEmpty(x.Address));
    }
}
