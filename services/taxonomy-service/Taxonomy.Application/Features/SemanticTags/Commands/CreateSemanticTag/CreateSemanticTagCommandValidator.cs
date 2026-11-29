using FluentValidation;

namespace Taxonomy.Application.Features.SemanticTags.Commands.CreateSemanticTag;

// Validator kiểm tra dữ liệu đầu vào cho CreateSemanticTagCommand
public class CreateSemanticTagCommandValidator : AbstractValidator<CreateSemanticTagCommand>
{
    public CreateSemanticTagCommandValidator()
    {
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
