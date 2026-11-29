namespace Content.Domain.Exceptions;

// Ngoại lệ nghiệp vụ cho các thao tác tài liệu học tập và tải tệp phương tiện
public sealed class StudyMaterialException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

