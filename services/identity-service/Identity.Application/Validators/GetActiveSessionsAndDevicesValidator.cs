using FluentValidation;
using Identity.Application.Features.Queries.Auth.GetActiveSessionsAndDevices;

namespace Identity.Application.Validators;

// Validator kiểm tra tham số phân trang và UserId cho truy vấn lấy phiên đăng nhập và thiết bị.
public sealed class GetActiveSessionsAndDevicesValidator : AbstractValidator<GetActiveSessionsAndDevicesQuery>
{
    public GetActiveSessionsAndDevicesValidator()
    {
        RuleFor(x => x.CurrentUserId)
            .GreaterThan(0).WithMessage("A valid user ID is required.");

        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("Page number must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("Page size must be between 1 and 100.");
    }
}
