using FluentValidation;
using Governance.Application.Features.Queries.AuditLogs;

namespace Governance.Application.Validators.AuditLogs;

public sealed class ExportSystemLogsValidator : AbstractValidator<ExportSystemLogsQuery>
{
    private static readonly string[] AllowedFormats = ["csv", "json"];

    public ExportSystemLogsValidator()
    {
        RuleFor(x => x.Format)
            .NotEmpty()
            .Must(f => AllowedFormats.Contains(f.ToLowerInvariant()))
            .WithMessage("Format must be either 'csv' or 'json'.");

        RuleFor(x => x.MaxRecords)
            .InclusiveBetween(1, 10000)
            .WithMessage("MaxRecords must be between 1 and 10000.");

        RuleFor(x => x)
            .Must(x => !x.FromUtc.HasValue || !x.ToUtc.HasValue || x.FromUtc <= x.ToUtc)
            .WithMessage("FromUtc must not be greater than ToUtc.");
    }
}
