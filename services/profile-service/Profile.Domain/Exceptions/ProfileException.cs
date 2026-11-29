using System;

namespace Profile.Domain.Exceptions;

// Lớp ngoại lệ cơ sở cho mọi lỗi nghiệp vụ trong Profile Service
public abstract class ProfileException : Exception
{
    protected ProfileException(string message) : base(message) { }
}

// Ngoại lệ 404 Not Found khi không tìm thấy tài nguyên (UserProfile, MutedTag, ...)
public sealed class ProfileNotFoundException : ProfileException
{
    public ProfileNotFoundException(string resource, object id)
        : base($"{resource} with identifier '{id}' was not found.") { }
}

// Ngoại lệ 409 Conflict khi vi phạm ràng buộc duy nhất hoặc trạng thái xung đột (trùng MutedTag, đang có yêu cầu export PENDING)
public sealed class ProfileConflictException : ProfileException
{
    public ProfileConflictException(string message) : base(message) { }
}

// Ngoại lệ 400 Bad Request khi dữ liệu đầu vào không vượt qua FluentValidation
public sealed class ProfileValidationException : ProfileException
{
    // Danh sách lỗi gom theo tên trường (Key = tên field, Value = mảng thông báo lỗi)
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ProfileValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = new Dictionary<string, string[]>(errors);
    }
}

// Ngoại lệ 403 Forbidden khi người dùng không có quyền truy cập (ví dụ: xem hồ sơ PRIVATE của người khác)
public sealed class ProfileForbiddenException : ProfileException
{
    public ProfileForbiddenException(string message)
        : base(message) { }
}
