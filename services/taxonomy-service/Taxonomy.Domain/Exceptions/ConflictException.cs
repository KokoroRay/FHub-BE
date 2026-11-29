namespace Taxonomy.Domain.Exceptions;

// Ngoại lệ xung đột dữ liệu nghiệp vụ (ánh xạ sang HTTP 409 Conflict)
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
