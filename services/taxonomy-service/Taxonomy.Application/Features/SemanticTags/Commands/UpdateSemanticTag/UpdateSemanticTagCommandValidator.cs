using FluentValidation;

namespace Taxonomy.Application.Features.SemanticTags.Commands.UpdateSemanticTag;

// Validator kiểm tra dữ liệu đầu vào cho UpdateSemanticTagCommand
public class UpdateSemanticTagCommandValidator : AbstractValidator<UpdateSemanticTagCommand>
{
    public UpdateSemanticTagCommandValidator()
    {
        RuleFor(x => x.SemanticTagId)
            .GreaterThan(0).WithMessage("ID thẻ ngữ nghĩa không hợp lệ.");

        RuleFor(x => x.TagName)
            .NotEmpty().WithMessage("Tên thẻ ngữ nghĩa không được để trống.")
            .MaximumLength(100).WithMessage("Tên thẻ ngữ nghĩa không được vượt quá 100 ký tự.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Mô tả thẻ ngữ nghĩa không được vượt quá 500 ký tự.");

        RuleFor(x => x.Status)
            .Must(s => string.IsNullOrEmpty(s) || s == "ACTIVE" || s == "PENDING" || s == "INACTIVE")
            .WithMessage("Trạng thái thẻ chỉ có thể là ACTIVE, PENDING hoặc INACTIVE.");
    }
}
