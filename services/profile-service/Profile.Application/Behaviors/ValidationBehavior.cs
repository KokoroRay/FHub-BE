using FluentValidation;
using MediatR;
using Profile.Domain.Exceptions;

namespace Profile.Application.Behaviors;

// Pipeline behavior của MediatR tự động chạy FluentValidation trước khi vào Handler (ném ProfileValidationException nếu lỗi)
public sealed class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        => _validators = validators;

    // Thực thi toàn bộ validator của request; nếu có lỗi thì gom theo tên trường và ném ngoại lệ
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Bỏ qua nếu request không có validator nào được đăng ký
        if (!_validators.Any())
            return await next(cancellationToken);

        // Chạy song song tất cả các validator áp dụng cho request
        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        // Gom các lỗi validation thành Dictionary<TênTrường, DanhSáchThôngBáoLỗi>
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
