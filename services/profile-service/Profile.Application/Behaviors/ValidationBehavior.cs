using FluentValidation;
using MediatR;
using Profile.Domain.Exceptions;

namespace Profile.Application.Behaviors;

// ╔══════════════════════════════════════════════════════════════════════════════╗
// ║  PROFILE SERVICE — VALIDATION BEHAVIOR (MediatR Pipeline)                   ║
// ║  Tầng: Application Layer                                                    ║
// ║  Mục đích: Tự động chạy tất cả Validators (FluentValidation) trước khi      ║
// ║            MediatR gọi đến Handler tương ứng. Nếu có lỗi, tự động ném       ║
// ║            Exception để chặn lại (Fail-fast).                               ║
// ║                                                                              ║
// ║  Lợi ích: Tách biệt hoàn toàn logic kiểm tra tính hợp lệ dữ liệu (Validate) ║
// ║           ra khỏi logic nghiệp vụ chính (Business Logic) trong Handler.     ║
// ╚══════════════════════════════════════════════════════════════════════════════╝
/// <summary>
/// Chặn luồng request, kiểm tra validation. Nếu sai -> ném ProfileValidationException.
/// Middleware sẽ bắt lỗi này và trả về JSON chuẩn RFC 7807 (400 Bad Request).
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        => _validators = validators;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
            return await next(cancellationToken);

        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = results
            .SelectMany(r => r.Errors)
            .Where(f => f != null)
            .GroupBy(f => f.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.ErrorMessage).ToArray());

        if (failures.Count > 0)
            throw new ProfileValidationException(failures);

        return await next(cancellationToken);
    }
}
