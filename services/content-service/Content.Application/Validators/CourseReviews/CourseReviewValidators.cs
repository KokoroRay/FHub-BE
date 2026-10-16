using Content.Application.DTOs.CourseReviews;
using Content.Application.Features.Commands.CourseReviews;
using FluentValidation;

namespace Content.Application.Validators.CourseReviews;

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
