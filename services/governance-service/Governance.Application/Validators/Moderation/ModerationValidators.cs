using System;
using System.Linq;
using FluentValidation;
using Governance.Application.Features.Commands.Moderation;
using Governance.Application.Features.Queries.Moderation;

namespace Governance.Application.Validators.Moderation;

// Validator kiểm tra tham số lệnh khóa/mở khóa thảo luận.
public sealed class LockUnlockDiscussionCommandValidator : AbstractValidator<LockUnlockDiscussionCommand>
{
    public LockUnlockDiscussionCommandValidator()
    {
        RuleFor(x => x.DiscussionId)
            .GreaterThan(0)
            .WithMessage("DiscussionId must be a positive integer.");

        RuleFor(x => x.PerformedByStaffId)
            .GreaterThan(0)
            .WithMessage("PerformedByStaffId must be a positive integer.");

        RuleFor(x => x.Reason)
            .MaximumLength(1000)
            .WithMessage("Reason must not exceed 1000 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Reason));
    }
}

// Validator kiểm tra tham số lệnh ẩn/hiện nội dung cộng đồng.
public sealed class HideUnhideContentCommandValidator : AbstractValidator<HideUnhideContentCommand>
{
    private static readonly string[] AllowedTargetTypes = ["QUESTION", "DISCUSSION", "ARTICLE", "ANSWER", "COMMENT"];

    public HideUnhideContentCommandValidator()
    {
        RuleFor(x => x.TargetId)
            .GreaterThan(0)
            .WithMessage("TargetId must be a positive integer.");

        RuleFor(x => x.TargetType)
            .NotEmpty()
            .WithMessage("TargetType is required.")
            .Must(t => AllowedTargetTypes.Contains(t.Trim().ToUpperInvariant()))
            .WithMessage($"TargetType must be one of: {string.Join(", ", AllowedTargetTypes)}.");

        RuleFor(x => x.PerformedByStaffId)
            .GreaterThan(0)
            .WithMessage("PerformedByStaffId must be a positive integer.");

        RuleFor(x => x.Reason)
            .MaximumLength(1000)
            .WithMessage("Reason must not exceed 1000 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Reason));
    }
}

// Validator kiểm tra tham số lệnh ghim/bỏ ghim thảo luận.
public sealed class PinUnpinDiscussionCommandValidator : AbstractValidator<PinUnpinDiscussionCommand>
{
    public PinUnpinDiscussionCommandValidator()
    {
        RuleFor(x => x.DiscussionId)
            .GreaterThan(0)
            .WithMessage("DiscussionId must be a positive integer.");

        RuleFor(x => x.PerformedByStaffId)
            .GreaterThan(0)
            .WithMessage("PerformedByStaffId must be a positive integer.");

        RuleFor(x => x.CourseNodeId)
            .GreaterThan(0)
            .WithMessage("CourseNodeId must be a positive integer.")
            .When(x => x.CourseNodeId.HasValue);

        RuleFor(x => x.Reason)
            .MaximumLength(1000)
            .WithMessage("Reason must not exceed 1000 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Reason));
    }
}

// Validator kiểm tra tham số lệnh phát cảnh báo tới người dùng.
public sealed class IssueWarningToUserCommandValidator : AbstractValidator<IssueWarningToUserCommand>
{
    public IssueWarningToUserCommandValidator()
    {
        RuleFor(x => x.TargetUserId)
            .GreaterThan(0)
            .WithMessage("TargetUserId must be a positive integer.");

        RuleFor(x => x.PerformedByStaffId)
            .GreaterThan(0)
            .WithMessage("PerformedByStaffId must be a positive integer.");

        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("Warning reason is mandatory.")
            .MinimumLength(3)
            .WithMessage("Warning reason must be at least 3 characters long.")
            .MaximumLength(1000)
            .WithMessage("Warning reason must not exceed 1000 characters.");

        RuleFor(x => x.ExpiresAt)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("ExpiresAt must be in the future.")
            .When(x => x.ExpiresAt.HasValue);
    }
}

// Validator kiểm tra tham số phân trang và bộ lọc danh sách nội dung cộng đồng.
public sealed class GetCommunityContentListQueryValidator : AbstractValidator<GetCommunityContentListQuery>
{
    public GetCommunityContentListQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithMessage("PageNumber must be greater than or equal to 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("PageSize must be between 1 and 100.");

        RuleFor(x => x.CourseNodeId)
            .GreaterThan(0)
            .WithMessage("CourseNodeId must be a positive integer.")
            .When(x => x.CourseNodeId.HasValue);
    }
}

// Validator kiểm tra loại và ID khi xem chi tiết nội dung cộng đồng.
public sealed class GetCommunityContentDetailQueryValidator : AbstractValidator<GetCommunityContentDetailQuery>
{
    public GetCommunityContentDetailQueryValidator()
    {
        RuleFor(x => x.TargetId)
            .GreaterThan(0)
            .WithMessage("TargetId must be a positive integer.");

        RuleFor(x => x.TargetType)
            .NotEmpty()
            .WithMessage("TargetType is required.");
    }
}
