using FluentValidation;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;

/// <summary>
/// Validates UpdateCampusCommand input before reaching the handler.
/// Rules aligned with Academic_Campus DB schema constraints.
/// </summary>
public class UpdateCampusCommandValidator : AbstractValidator<UpdateCampusCommand>
{
    public UpdateCampusCommandValidator()
    {
        // CampusId: Phải là số nguyên dương hợp lệ
        RuleFor(x => x.CampusId)
            .GreaterThan(0).WithMessage("Campus ID must be a positive integer.");

        // CampusCode: Bắt buộc, tối đa 20 ký tự
        RuleFor(x => x.CampusCode)
            .NotEmpty().WithMessage("Campus code is required.")
            .MaximumLength(20).WithMessage("Campus code must not exceed 20 characters.");

        // CampusName: Bắt buộc, tối đa 150 ký tự (giảm từ 255 theo DB mới)
        RuleFor(x => x.CampusName)
            .NotEmpty().WithMessage("Campus name is required.")
            .MaximumLength(150).WithMessage("Campus name must not exceed 150 characters.");

        // Address: Không bắt buộc, tối đa 300 ký tự nếu có
        RuleFor(x => x.Address)
            .MaximumLength(300).WithMessage("Address must not exceed 300 characters.")
            .When(x => x.Address != null);
    }
}
