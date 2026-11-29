using FluentValidation;
using Governance.Application.Features.Queries.AuditLogs;

namespace Governance.Application.Validators.AuditLogs;

// Validator kiểm tra mã ID hợp lệ khi xem chi tiết nhật ký kiểm toán.
public sealed class GetAuditLogDetailValidator : AbstractValidator<GetAuditLogDetailQuery>
{
    public GetAuditLogDetailValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0)
            .WithMessage("Audit log ID must be greater than 0.");
    }
}
