namespace Identity.Domain.Exceptions;

// Ngoại lệ cơ sở cho các lỗi nghiệp vụ trong Identity Service
public class IdentityException : Exception
{
    public IdentityException(string message) : base(message) { }
    public IdentityException(string message, Exception innerException) : base(message, innerException) { }
}

// Ngoại lệ khi không tìm thấy tài nguyên yêu cầu (ánh xạ HTTP 404)
public class NotFoundException : IdentityException
{
    public NotFoundException(string name, object key)
        : base($"Entity \"{name}\" ({key}) was not found.") { }

    public NotFoundException(string message) : base(message) { }
}

// Ngoại lệ khi xảy ra xung đột dữ liệu, ví dụ trùng email hoặc bản ghi đã tồn tại (ánh xạ HTTP 409)
public class ConflictException : IdentityException
{
    public ConflictException(string message) : base(message) { }
}

// Ngoại lệ khi yêu cầu chưa được xác thực hoặc thông tin đăng nhập không hợp lệ (ánh xạ HTTP 401)
public class UnauthorizedException : IdentityException
{
    public UnauthorizedException(string message) : base(message) { }
}

// Ngoại lệ khi người dùng không có quyền thực hiện thao tác (ánh xạ HTTP 403)
public class ForbiddenException : IdentityException
{
    public ForbiddenException(string message) : base(message) { }
}

// Ngoại lệ khi tài khoản bị khóa tạm thời do đăng nhập sai nhiều lần, kèm mốc thời gian mở khóa
public class AccountLockedException : ForbiddenException
{
    public DateTime? LockedUntil { get; }

    public AccountLockedException(DateTime? lockedUntil, string message = "Account is temporarily locked due to multiple failed login attempts.")
        : base(message)
    {
        LockedUntil = lockedUntil;
    }
}

// Ngoại lệ gom danh sách lỗi kiểm tra dữ liệu đầu vào theo từng trường (ánh xạ HTTP 400)
public sealed class IdentityValidationException : IdentityException
{
    public IDictionary<string, string[]> Errors { get; }

    public IdentityValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }

    public IdentityValidationException(string field, string error)
        : base("One or more validation errors occurred.")
    {
        Errors = new Dictionary<string, string[]>
        {
            { field, new[] { error } }
        };
    }
}
