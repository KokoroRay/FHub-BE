using FluentValidation;

namespace Governance.Application.Features.AuditLogs.Queries.ExportAuditLogs;

public class ExportAuditLogsQueryValidator : AbstractValidator<ExportAuditLogsQuery>
{
    public ExportAuditLogsQueryValidator()
    {
        RuleFor(x => x.Format)
            .Must(f => string.Equals(f, "csv", StringComparison.OrdinalIgnoreCase) || string.Equals(f, "json", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Export format must be either 'csv' or 'json'.");

        RuleFor(x => x.MaxRecords)
            .GreaterThan(0).WithMessage("MaxRecords must be greater than 0.")
            .LessThanOrEqualTo(10000).WithMessage("MaxRecords cannot exceed 10000.");

        RuleFor(x => x)
            .Must(x => !x.FromDate.HasValue || !x.ToDate.HasValue || x.FromDate <= x.ToDate)
            .WithMessage("FromDate cannot be later than ToDate.");
    }
}
