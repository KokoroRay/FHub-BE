namespace Content.Domain.Exceptions;

// Ngoại lệ nghiệp vụ cho các thao tác quản lý bài viết và tin tức
public sealed class ArticleException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
