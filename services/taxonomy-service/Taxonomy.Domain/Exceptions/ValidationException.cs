namespace Taxonomy.Domain.Exceptions;

// Ngoại lệ kiểm tra tính hợp lệ dữ liệu đầu vào kèm danh sách lỗi theo từng trường (HTTP 400 Bad Request)
public class ValidationException : Exception
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationException() : base("One or more validation failures have occurred.")
    {
        Errors = new Dictionary<string, string[]>();
    }

    public ValidationException(IDictionary<string, string[]> errors) : base("One or more validation failures have occurred.")
    {
        Errors = errors;
    }

    public ValidationException(string propertyName, string errorMessage) : base(errorMessage)
    {
        Errors = new Dictionary<string, string[]>
        {
            { propertyName, new[] { errorMessage } }
        };
    }

    public ValidationException(string errorMessage) : base(errorMessage)
    {
        Errors = new Dictionary<string, string[]>
        {
            { "General", new[] { errorMessage } }
        };
    }
}
