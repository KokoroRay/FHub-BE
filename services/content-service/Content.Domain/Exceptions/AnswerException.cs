namespace Content.Domain.Exceptions;

// Ngoại lệ nghiệp vụ cho các thao tác liên quan đến câu trả lời và câu trả lời chuyên gia Alumni
public sealed class AnswerException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

