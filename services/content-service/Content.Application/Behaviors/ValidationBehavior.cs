using FluentValidation;
using MediatR;

namespace Content.Application.Behaviors;

// Pipeline behavior của MediatR tự động chạy các FluentValidation validator trước khi gọi handler.
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        // Chạy tuần tự toàn bộ validator của request và gom tất cả lỗi phát sinh
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in validators)
            failures.AddRange((await validator.ValidateAsync(request, ct)).Errors);
        if (failures.Count > 0) throw new ValidationException(failures);
        return await next(ct);
    }
}
