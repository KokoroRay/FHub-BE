namespace Content.Domain.Exceptions;

// Ngoại lệ nghiệp vụ cho các thao tác câu hỏi và bình luận Q&A
public sealed class QuestionException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
