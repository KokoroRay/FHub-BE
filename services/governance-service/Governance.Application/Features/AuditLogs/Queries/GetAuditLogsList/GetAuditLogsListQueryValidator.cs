using FluentValidation;

namespace Governance.Application.Features.AuditLogs.Queries.GetAuditLogsList;

public class GetAuditLogsListQueryValidator : AbstractValidator<GetAuditLogsListQuery>
{
    public GetAuditLogsListQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("PageNumber must be at least 1.");

        RuleFor(x => x.PageSize)
            .GreaterThanOrEqualTo(1).WithMessage("PageSize must be at least 1.")
            .LessThanOrEqualTo(100).WithMessage("PageSize cannot exceed 100.");

        RuleFor(x => x)
            .Must(x => !x.FromDate.HasValue || !x.ToDate.HasValue || x.FromDate <= x.ToDate)
            .WithMessage("FromDate cannot be later than ToDate.");
    }
}
