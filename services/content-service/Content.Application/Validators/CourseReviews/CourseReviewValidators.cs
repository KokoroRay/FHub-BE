using Content.Application.DTOs.CourseReviews;
using Content.Application.Features.Commands.CourseReviews;
using FluentValidation;

namespace Content.Application.Validators.CourseReviews;

// Bộ kiểm tra hợp lệ cho payload tạo đánh giá môn học.
public sealed class CreateCourseReviewRequestValidator : AbstractValidator<CreateCourseReviewRequest>
{
    public CreateCourseReviewRequestValidator()
    {
        RuleFor(x => x.CourseId)
            .GreaterThan(0).WithMessage("CourseId must be a positive integer.");

        RuleFor(x => x.SemesterCode)
            .NotEmpty().WithMessage("SemesterCode is required.")
            .MaximumLength(20).WithMessage("SemesterCode must not exceed 20 characters.")
            .Must(CourseReviewTextRules.IsValidSemesterCode)
            .WithMessage("SemesterCode contains invalid characters. Only alphanumeric, dashes and underscores are allowed.");

        RuleFor(x => x.AcademicYear)
            .InclusiveBetween((short)2000, (short)2100)
            .WithMessage("AcademicYear must be between 2000 and 2100.");

        RuleFor(x => x.OverallRating)
            .InclusiveBetween((short)1, (short)5)
            .WithMessage("OverallRating must be between 1 and 5.");

        RuleFor(x => x.DifficultyRating)
            .InclusiveBetween((short)1, (short)5)
            .WithMessage("DifficultyRating must be between 1 and 5.");

        RuleFor(x => x.WorkloadRating)
            .InclusiveBetween((short)1, (short)5)
            .WithMessage("WorkloadRating must be between 1 and 5.");

        When(x => x.WorkloadHoursPerWeek.HasValue, () =>
        {
            RuleFor(x => x.WorkloadHoursPerWeek)
                .GreaterThanOrEqualTo(0m).WithMessage("WorkloadHoursPerWeek must be greater than or equal to 0.")
                .LessThanOrEqualTo(168m).WithMessage("WorkloadHoursPerWeek cannot exceed 168 hours per week.");
        });

        When(x => !string.IsNullOrEmpty(x.ReviewContent), () =>
        {
            RuleFor(x => x.ReviewContent!)
                .MaximumLength(10000).WithMessage("ReviewContent must not exceed 10000 characters.")
                .Must(r => CourseReviewTextRules.NotContainControlCharacters(r, true))
                .WithMessage("ReviewContent contains invalid control characters.")
                .Must(CourseReviewTextRules.NotContainHtmlOrScript)
                .WithMessage("ReviewContent must not contain HTML tags or script injection.");
        });

        When(x => !string.IsNullOrEmpty(x.SurvivalTips), () =>
        {
            RuleFor(x => x.SurvivalTips!)
                .MaximumLength(10000).WithMessage("SurvivalTips must not exceed 10000 characters.")
                .Must(t => CourseReviewTextRules.NotContainControlCharacters(t, true))
                .WithMessage("SurvivalTips contains invalid control characters.")
                .Must(CourseReviewTextRules.NotContainHtmlOrScript)
                .WithMessage("SurvivalTips must not contain HTML tags or script injection.");
        });

        When(x => x.SemanticTagIds != null, () =>
        {
            RuleFor(x => x.SemanticTagIds!)
                .Must(ids => ids.Length <= 10).WithMessage("A maximum of 10 semantic tags is allowed.")
                .Must(ids => ids.All(id => id > 0)).WithMessage("All semantic tag IDs must be positive integers.")
                .Must(ids => ids.Distinct().Count() == ids.Length).WithMessage("Semantic tag IDs must be distinct.");
        });
    }
}

// Bộ kiểm tra hợp lệ cho lệnh tạo đánh giá môn học.
public sealed class CreateCourseReviewCommandValidator : AbstractValidator<CreateCourseReviewCommand>
{
    public CreateCourseReviewCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull().WithMessage("Request payload is required.")
            .SetValidator(new CreateCourseReviewRequestValidator());
    }
}

// Bộ kiểm tra hợp lệ cho payload cập nhật đánh giá môn học.
public sealed class UpdateCourseReviewRequestValidator : AbstractValidator<UpdateCourseReviewRequest>
{
    public UpdateCourseReviewRequestValidator()
    {
        RuleFor(x => x.OverallRating)
            .InclusiveBetween((short)1, (short)5)
            .WithMessage("OverallRating must be between 1 and 5.");

        RuleFor(x => x.DifficultyRating)
            .InclusiveBetween((short)1, (short)5)
            .WithMessage("DifficultyRating must be between 1 and 5.");

        RuleFor(x => x.WorkloadRating)
            .InclusiveBetween((short)1, (short)5)
            .WithMessage("WorkloadRating must be between 1 and 5.");

        When(x => x.WorkloadHoursPerWeek.HasValue, () =>
        {
            RuleFor(x => x.WorkloadHoursPerWeek)
                .GreaterThanOrEqualTo(0m).WithMessage("WorkloadHoursPerWeek must be greater than or equal to 0.")
                .LessThanOrEqualTo(168m).WithMessage("WorkloadHoursPerWeek cannot exceed 168 hours per week.");
        });

        When(x => !string.IsNullOrEmpty(x.ReviewContent), () =>
        {
            RuleFor(x => x.ReviewContent!)
                .MaximumLength(10000).WithMessage("ReviewContent must not exceed 10000 characters.")
                .Must(r => CourseReviewTextRules.NotContainControlCharacters(r, true))
                .WithMessage("ReviewContent contains invalid control characters.")
                .Must(CourseReviewTextRules.NotContainHtmlOrScript)
                .WithMessage("ReviewContent must not contain HTML tags or script injection.");
        });

        When(x => !string.IsNullOrEmpty(x.SurvivalTips), () =>
        {
            RuleFor(x => x.SurvivalTips!)
                .MaximumLength(10000).WithMessage("SurvivalTips must not exceed 10000 characters.")
                .Must(t => CourseReviewTextRules.NotContainControlCharacters(t, true))
                .WithMessage("SurvivalTips contains invalid control characters.")
                .Must(CourseReviewTextRules.NotContainHtmlOrScript)
                .WithMessage("SurvivalTips must not contain HTML tags or script injection.");
        });

        When(x => x.SemanticTagIds != null, () =>
        {
            RuleFor(x => x.SemanticTagIds!)
                .Must(ids => ids.Length <= 10).WithMessage("A maximum of 10 semantic tags is allowed.")
                .Must(ids => ids.All(id => id > 0)).WithMessage("All semantic tag IDs must be positive integers.")
                .Must(ids => ids.Distinct().Count() == ids.Length).WithMessage("Semantic tag IDs must be distinct.");
        });
    }
}

// Bộ kiểm tra hợp lệ cho lệnh cập nhật đánh giá môn học.
public sealed class UpdateCourseReviewCommandValidator : AbstractValidator<UpdateCourseReviewCommand>
{
    public UpdateCourseReviewCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.CourseReviewId)
            .GreaterThan(0).WithMessage("CourseReviewId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull().WithMessage("Request payload is required.")
            .SetValidator(new UpdateCourseReviewRequestValidator());
    }
}

// Bộ kiểm tra hợp lệ cho lệnh xóa đánh giá môn học.
public sealed class DeleteCourseReviewCommandValidator : AbstractValidator<DeleteCourseReviewCommand>
{
    public DeleteCourseReviewCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.CourseReviewId)
            .GreaterThan(0).WithMessage("CourseReviewId must be a positive integer.");
    }
}

// Bộ kiểm tra hợp lệ cho truy vấn danh sách đánh giá môn học.
public sealed class GetCourseReviewsListQueryValidator : AbstractValidator<Features.Queries.CourseReviews.GetCourseReviewsListQuery>
{
    private static readonly HashSet<string> AllowedSortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "newest", "oldest", "createdat_desc", "createdat_asc",
        "rating_desc", "rating_asc", "difficulty_desc", "workload_desc"
    };

    public GetCourseReviewsListQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("PageNumber must be greater than or equal to 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");

        When(x => x.CourseId.HasValue, () =>
        {
            RuleFor(x => x.CourseId!.Value)
                .GreaterThan(0).WithMessage("CourseId must be a positive integer.");
        });

        When(x => !string.IsNullOrEmpty(x.SemesterCode), () =>
        {
            RuleFor(x => x.SemesterCode!)
                .Must(CourseReviewTextRules.IsValidSemesterCode)
                .WithMessage("SemesterCode contains invalid characters.");
        });

        When(x => x.AcademicYear.HasValue, () =>
        {
            RuleFor(x => x.AcademicYear!.Value)
                .InclusiveBetween((short)2000, (short)2100)
                .WithMessage("AcademicYear must be between 2000 and 2100.");
        });

        When(x => x.MinRating.HasValue, () =>
        {
            RuleFor(x => x.MinRating!.Value)
                .InclusiveBetween((short)1, (short)5)
                .WithMessage("MinRating must be between 1 and 5.");
        });

        When(x => x.MaxRating.HasValue, () =>
        {
            RuleFor(x => x.MaxRating!.Value)
                .InclusiveBetween((short)1, (short)5)
                .WithMessage("MaxRating must be between 1 and 5.");
        });

        When(x => x.SemanticTagId.HasValue, () =>
        {
            RuleFor(x => x.SemanticTagId!.Value)
                .GreaterThan(0).WithMessage("SemanticTagId must be a positive integer.");
        });

        When(x => !string.IsNullOrEmpty(x.Search), () =>
        {
            RuleFor(x => x.Search!)
                .MaximumLength(100).WithMessage("Search keyword must not exceed 100 characters.")
                .Must(CourseReviewTextRules.NotContainHtmlOrScript)
                .WithMessage("Search keyword must not contain HTML tags or script injection.");
        });

        When(x => !string.IsNullOrEmpty(x.SortBy), () =>
        {
            RuleFor(x => x.SortBy!)
                .Must(AllowedSortFields.Contains)
                .WithMessage("SortBy must be one of: newest, oldest, rating_desc, rating_asc, difficulty_desc, workload_desc.");
        });
    }
}

// Bộ kiểm tra hợp lệ cho truy vấn chi tiết đánh giá môn học.
public sealed class GetCourseReviewDetailQueryValidator : AbstractValidator<Features.Queries.CourseReviews.GetCourseReviewDetailQuery>
{
    public GetCourseReviewDetailQueryValidator()
    {
        RuleFor(x => x.CourseReviewId)
            .GreaterThan(0).WithMessage("CourseReviewId must be a positive integer.");
    }
}
