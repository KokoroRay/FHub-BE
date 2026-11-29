namespace Content.Domain.Exceptions;

// Ngoại lệ nghiệp vụ cho các thao tác quản lý chuỗi nội dung (Series)
public sealed class SeriesException(string code, string message)
    : Exception(message)
{
    public string Code { get; } = code;
}
