namespace Content.Domain.Exceptions;

// Ngoại lệ nghiệp vụ cho các thao tác đánh giá môn học (Course Review)
public sealed class CourseReviewException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
