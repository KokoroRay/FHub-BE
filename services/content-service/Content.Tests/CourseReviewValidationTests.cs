using Content.Application.DTOs.CourseReviews;
using Content.Application.Features.Commands.CourseReviews;
using Content.Application.Features.Queries.CourseReviews;
using Content.Application.Validators.CourseReviews;
using Xunit;

namespace Content.Tests;

public sealed class CourseReviewValidationTests
{
    private static CreateCourseReviewRequest ValidCreateRequest => new(
        CourseId: 101,
        SemesterCode: "FALL2026",
        AcademicYear: 2026,
        OverallRating: 5,
        DifficultyRating: 4,
        WorkloadRating: 3,
        WorkloadHoursPerWeek: 12.5m,
        ReviewContent: "Mon hoc rat hay, can lam nhieu lab va assignment dung deadline.",
        SurvivalTips: "Nen hoc truoc cac design patterns va luyen coding tren LeetCode.",
        IsAnonymous: false,
        SemanticTagIds: [1, 2, 3]);

    [Fact]
    public void Valid_request_passes_validation()
    {
        var validator = new CreateCourseReviewRequestValidator();
        var result = validator.Validate(ValidCreateRequest);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Invalid_course_id_is_rejected(long invalidCourseId)
    {
        var req = ValidCreateRequest with { CourseId = invalidCourseId };
        var result = new CreateCourseReviewRequestValidator().Validate(req);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateCourseReviewRequest.CourseId));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("FALL@2026!")]
    [InlineData("THIS_SEMESTER_CODE_IS_WAY_TOO_LONG_FOR_THE_LIMIT")]
    public void Invalid_semester_code_is_rejected(string invalidSemesterCode)
    {
        var req = ValidCreateRequest with { SemesterCode = invalidSemesterCode };
        var result = new CreateCourseReviewRequestValidator().Validate(req);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateCourseReviewRequest.SemesterCode));
    }

    [Theory]
    [InlineData(1999)]
    [InlineData(2101)]
    public void Invalid_academic_year_is_rejected(short invalidYear)
    {
        var req = ValidCreateRequest with { AcademicYear = invalidYear };
        var result = new CreateCourseReviewRequestValidator().Validate(req);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateCourseReviewRequest.AcademicYear));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void Invalid_ratings_are_rejected(short invalidRating)
    {
        var validator = new CreateCourseReviewRequestValidator();

        var req1 = ValidCreateRequest with { OverallRating = invalidRating };
        var res1 = validator.Validate(req1);
        Assert.False(res1.IsValid);

        var req2 = ValidCreateRequest with { DifficultyRating = invalidRating };
        var res2 = validator.Validate(req2);
        Assert.False(res2.IsValid);

        var req3 = ValidCreateRequest with { WorkloadRating = invalidRating };
        var res3 = validator.Validate(req3);
        Assert.False(res3.IsValid);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(-10.0)]
    [InlineData(168.1)]
    [InlineData(200.0)]
    public void Invalid_workload_hours_are_rejected(decimal invalidHours)
    {
        var req = ValidCreateRequest with { WorkloadHoursPerWeek = invalidHours };
        var result = new CreateCourseReviewRequestValidator().Validate(req);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateCourseReviewRequest.WorkloadHoursPerWeek));
    }

    [Theory]
    [InlineData("<script>alert('xss')</script>")]
    [InlineData("<b>Bold Content</b>")]
    [InlineData("javascript:alert(1)")]
    public void Dangerous_content_is_rejected(string dangerousText)
    {
        var validator = new CreateCourseReviewRequestValidator();

        var reqReview = ValidCreateRequest with { ReviewContent = dangerousText };
        var resReview = validator.Validate(reqReview);
        Assert.False(resReview.IsValid);

        var reqTips = ValidCreateRequest with { SurvivalTips = dangerousText };
        var resTips = validator.Validate(reqTips);
        Assert.False(resTips.IsValid);
    }

    [Fact]
    public void Invalid_semantic_tags_are_rejected()
    {
        var validator = new CreateCourseReviewRequestValidator();

        // More than 10 tags
        var reqTooMany = ValidCreateRequest with { SemanticTagIds = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11] };
        Assert.False(validator.Validate(reqTooMany).IsValid);

        // Non-positive ID
        var reqNegative = ValidCreateRequest with { SemanticTagIds = [1, -5] };
        Assert.False(validator.Validate(reqNegative).IsValid);

        // Duplicates
        var reqDuplicates = ValidCreateRequest with { SemanticTagIds = [1, 2, 2] };
        Assert.False(validator.Validate(reqDuplicates).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Invalid_command_user_id_is_rejected(long invalidUserId)
    {
        var command = new CreateCourseReviewCommand(invalidUserId, ValidCreateRequest);
        var result = new CreateCourseReviewCommandValidator().Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateCourseReviewCommand.UserId));
    }

    [Fact]
    public void Valid_list_query_passes_validation()
    {
        var query = new GetCourseReviewsListQuery(
            CurrentUserId: 1,
            CourseId: 10,
            SemesterCode: "FALL2026",
            AcademicYear: 2026,
            MinRating: 3,
            MaxRating: 5,
            SemanticTagId: 2,
            Mine: true,
            Search: "Java",
            SortBy: "rating_desc",
            PageNumber: 1,
            PageSize: 20);

        var result = new GetCourseReviewsListQueryValidator().Validate(query);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Invalid_page_number_is_rejected(int invalidPage)
    {
        var query = new GetCourseReviewsListQuery(null, PageNumber: invalidPage);
        var result = new GetCourseReviewsListQueryValidator().Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GetCourseReviewsListQuery.PageNumber));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Invalid_page_size_is_rejected(int invalidSize)
    {
        var query = new GetCourseReviewsListQuery(null, PageSize: invalidSize);
        var result = new GetCourseReviewsListQueryValidator().Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GetCourseReviewsListQuery.PageSize));
    }

    [Theory]
    [InlineData("invalid_sort")]
    [InlineData("unknown")]
    public void Invalid_sort_by_is_rejected(string invalidSort)
    {
        var query = new GetCourseReviewsListQuery(null, SortBy: invalidSort);
        var result = new GetCourseReviewsListQueryValidator().Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GetCourseReviewsListQuery.SortBy));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Invalid_detail_query_review_id_is_rejected(long invalidId)
    {
        var query = new GetCourseReviewDetailQuery(null, invalidId);
        var result = new GetCourseReviewDetailQueryValidator().Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GetCourseReviewDetailQuery.CourseReviewId));
    }

    [Fact]
    public void Valid_update_request_passes_validation()
    {
        var req = new UpdateCourseReviewRequest(
            OverallRating: 4,
            DifficultyRating: 3,
            WorkloadRating: 4,
            WorkloadHoursPerWeek: 14.0m,
            ReviewContent: "Updated review content",
            SurvivalTips: "Updated survival tips",
            IsAnonymous: true,
            SemanticTagIds: [1, 2]);

        var result = new UpdateCourseReviewRequestValidator().Validate(req);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Invalid_update_ratings_are_rejected(short invalidRating)
    {
        var validator = new UpdateCourseReviewRequestValidator();

        var req1 = new UpdateCourseReviewRequest(invalidRating, 3, 3);
        Assert.False(validator.Validate(req1).IsValid);

        var req2 = new UpdateCourseReviewRequest(3, invalidRating, 3);
        Assert.False(validator.Validate(req2).IsValid);

        var req3 = new UpdateCourseReviewRequest(3, 3, invalidRating);
        Assert.False(validator.Validate(req3).IsValid);
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(169.0)]
    public void Invalid_update_workload_hours_are_rejected(decimal invalidHours)
    {
        var req = new UpdateCourseReviewRequest(3, 3, 3, WorkloadHoursPerWeek: invalidHours);
        var result = new UpdateCourseReviewRequestValidator().Validate(req);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateCourseReviewRequest.WorkloadHoursPerWeek));
    }

    [Theory]
    [InlineData("<script>alert('xss')</script>")]
    [InlineData("<b>Injected Tag</b>")]
    public void Dangerous_update_content_is_rejected(string dangerousContent)
    {
        var validator = new UpdateCourseReviewRequestValidator();

        var req1 = new UpdateCourseReviewRequest(3, 3, 3, ReviewContent: dangerousContent);
        Assert.False(validator.Validate(req1).IsValid);

        var req2 = new UpdateCourseReviewRequest(3, 3, 3, SurvivalTips: dangerousContent);
        Assert.False(validator.Validate(req2).IsValid);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, 0)]
    public void Invalid_update_command_ids_are_rejected(long userId, long reviewId)
    {
        var req = new UpdateCourseReviewRequest(4, 3, 3);
        var command = new UpdateCourseReviewCommand(userId, reviewId, req);
        var result = new UpdateCourseReviewCommandValidator().Validate(command);
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Valid_delete_command_passes_validation()
    {
        var command = new DeleteCourseReviewCommand(UserId: 10, CourseReviewId: 55);
        var result = new DeleteCourseReviewCommandValidator().Validate(command);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0, 55)]
    [InlineData(-1, 55)]
    [InlineData(10, 0)]
    [InlineData(10, -5)]
    public void Invalid_delete_command_ids_are_rejected(long userId, long reviewId)
    {
        var command = new DeleteCourseReviewCommand(userId, reviewId);
        var result = new DeleteCourseReviewCommandValidator().Validate(command);
        Assert.False(result.IsValid);
    }
}
