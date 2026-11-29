using FluentValidation;
using MediatR;
using Identity.Domain.Exceptions;

namespace Identity.Application.Behaviors;

// Pipeline behavior của MediatR chạy tất cả validator FluentValidation trước khi vào handler.
// Ném IdentityValidationException khi không hợp lệ để middleware trả về HTTP 400.
public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
            return await next();

        // Chạy song song tất cả validator đã đăng ký cho request hiện tại
        var context = new ValidationContext<TRequest>(request);

        var validationResults = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        // Gom nhóm lỗi theo tên thuộc tính và ném ngoại lệ nếu có lỗi
        if (failures.Count > 0)
        {
            var errors = failures
                .GroupBy(e => e.PropertyName, e => e.ErrorMessage)
                .ToDictionary(g => g.Key, g => g.ToArray());

            throw new IdentityValidationException(errors);
        }

        return await next();
    }
}
