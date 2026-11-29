namespace Taxonomy.Domain.Exceptions;

// Ngoại lệ khi không tìm thấy tài nguyên yêu cầu (ánh xạ sang HTTP 404 Not Found)
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }

    public NotFoundException(string name, object key) : base($"Entity \"{name}\" ({key}) was not found.")
    {
    }
}
