using System;

namespace Profile.Domain.Exceptions;

// ╔══════════════════════════════════════════════════════════════════════════════╗
// ║  PROFILE SERVICE — DOMAIN EXCEPTIONS                                        ║
// ║  Tầng: Domain Layer                                                         ║
// ║  Mục đích: Định nghĩa các loại lỗi nghiệp vụ (Business Exception)          ║
// ║            tuân theo chuẩn RFC 7807 (Problem Details for HTTP APIs).        ║
// ║                                                                              ║
// ║  Cách hoạt động:                                                             ║
// ║    1. Handler/Service ném (throw) exception khi có lỗi nghiệp vụ.           ║
// ║    2. ExceptionHandlingMiddleware ở tầng API bắt và chuyển thành            ║
// ║       JSON response chuẩn với đúng HTTP Status Code.                        ║
// ╚══════════════════════════════════════════════════════════════════════════════╝

/// <summary>
/// [BASE] Abstract base class cho tất cả lỗi trong Profile Service.
/// Mọi exception nghiệp vụ đều kế thừa từ đây để dễ catch toàn bộ 1 lần.
/// </summary>
public abstract class ProfileException : Exception
{
    protected ProfileException(string message) : base(message) { }
}

/// <summary>
/// [404 Not Found] Ném ra khi không tìm thấy tài nguyên trong Database.
/// Ví dụ: UserId = 1 không có record trong bảng UserProfiles.
/// </summary>
/// <example>
///   throw new ProfileNotFoundException("UserProfile", userId);
///   // Tạo message: "UserProfile with identifier '1' was not found."
/// </example>
public sealed class ProfileNotFoundException : ProfileException
{
    /// <param name="resource">Tên của resource không tìm thấy (ví dụ: "UserProfile", "MutedTag").</param>
    /// <param name="id">ID của resource đó (ví dụ: userId, semanticTagId).</param>
    public ProfileNotFoundException(string resource, object id)
        : base($"{resource} with identifier '{id}' was not found.") { }
}

/// <summary>
/// [409 Conflict] Ném ra khi có xung đột nghiệp vụ, ví dụ:
/// - Thêm MutedTag đã tồn tại.
/// - Tạo DataExportRequest khi đã có 1 request đang PENDING.
/// </summary>
public sealed class ProfileConflictException : ProfileException
{
    public ProfileConflictException(string message) : base(message) { }
}

/// <summary>
/// [400 Bad Request] Ném ra khi dữ liệu đầu vào không hợp lệ.
/// Được ném bởi ValidationBehavior (MediatR Pipeline) sau khi FluentValidation kiểm tra thất bại.
/// Chứa Dictionary lỗi theo từng field để trả về đầy đủ thông tin cho frontend.
/// </summary>
public sealed class ProfileValidationException : ProfileException
{
    /// <summary>
    /// Dictionary chứa lỗi theo từng field.
    /// Key = Tên field (ví dụ "Bio"), Value = Danh sách lỗi của field đó.
    /// </summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ProfileValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = new Dictionary<string, string[]>(errors);
    }
}

/// <summary>
/// [403 Forbidden] Ném ra khi người dùng không có quyền thực hiện thao tác.
/// Ví dụ: Cố gắng sửa profile của người khác.
/// </summary>
public sealed class ProfileForbiddenException : ProfileException
{
    public ProfileForbiddenException(string message)
        : base(message) { }
}
