using FluentValidation;

namespace Taxonomy.Application.Features.SemanticTags.Commands.MergeSemanticTags;

// Validator kiểm tra dữ liệu đầu vào cho MergeSemanticTagsCommand
public class MergeSemanticTagsCommandValidator : AbstractValidator<MergeSemanticTagsCommand>
{
    public MergeSemanticTagsCommandValidator()
    {
        RuleFor(x => x.DestinationTagId)
            .GreaterThan(0).WithMessage("ID thẻ đích phải lớn hơn 0.");

        RuleFor(x => x.SourceTagIds)
            .NotEmpty().WithMessage("Danh sách thẻ nguồn không được để trống.")
            .Must((cmd, list) => list == null || !list.Contains(cmd.DestinationTagId))
            .WithMessage("Thẻ đích không được nằm trong danh sách thẻ nguồn cần gộp.");
    }
}
