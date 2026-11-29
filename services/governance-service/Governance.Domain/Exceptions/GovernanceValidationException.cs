namespace Governance.Domain.Exceptions;

// Ngoại lệ khi dữ liệu đầu vào vi phạm một hoặc nhiều quy tắc kiểm tra (ánh xạ sang HTTP 400)
public sealed class GovernanceValidationException : GovernanceException
{
    public IDictionary<string, string[]> Errors { get; }

    public GovernanceValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }

    public GovernanceValidationException(string field, string error)
        : base(error)
    {
        Errors = new Dictionary<string, string[]>
        {
            { field, new[] { error } }
        };
    }
}
