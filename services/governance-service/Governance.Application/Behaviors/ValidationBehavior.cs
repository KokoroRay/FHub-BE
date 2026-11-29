using FluentValidation;
using MediatR;
using Governance.Domain.Exceptions;

namespace Governance.Application.Behaviors;

// Pipeline behavior của MediatR chạy các FluentValidation validator trước handler; ném GovernanceValidationException khi lỗi để middleware trả HTTP 400.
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
        // Bỏ qua nếu request không có validator nào được đăng ký
        if (!_validators.Any())
            return await next();

        // Chạy song song tất cả validator cho request hiện tại
        var validationResults = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(new ValidationContext<TRequest>(request), cancellationToken)));

        // Gom toàn bộ lỗi xác thực từ các validator
        var failures = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        // Nếu có lỗi, nhóm theo tên thuộc tính và ném ngoại lệ xác thực
        if (failures.Count > 0)
        {
            var errors = failures
                .GroupBy(e => e.PropertyName, e => e.ErrorMessage)
                .ToDictionary(g => g.Key, g => g.ToArray());

            throw new GovernanceValidationException(errors);
        }

        return await next();
    }
}
