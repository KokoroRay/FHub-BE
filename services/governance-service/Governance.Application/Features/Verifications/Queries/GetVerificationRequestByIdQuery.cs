using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Interfaces;
using Governance.Domain.Exceptions;

namespace Governance.Application.Features.Verifications.Queries;

public record GetVerificationRequestByIdQuery(int VerificationRequestId) : IRequest<VerificationRequestDto>;

public class GetVerificationRequestByIdQueryHandler : IRequestHandler<GetVerificationRequestByIdQuery, VerificationRequestDto>
{
    private readonly IGovernanceDbContext _context;

    public GetVerificationRequestByIdQueryHandler(IGovernanceDbContext context)
    {
        _context = context;
    }

    public async Task<VerificationRequestDto> Handle(GetVerificationRequestByIdQuery request, CancellationToken cancellationToken)
    {
        var v = await _context.AccountVerificationRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.VerificationRequestId == request.VerificationRequestId, cancellationToken);

        if (v == null)
        {
            throw new NotFoundException("AccountVerificationRequest", request.VerificationRequestId);
        }

        return new VerificationRequestDto
        {
            VerificationRequestId = v.VerificationRequestId,
            UserId = v.UserId,
            TargetRole = v.TargetRole,
            FullName = v.FullName,
            PersonalEmail = v.PersonalEmail,
            StudentCode = v.StudentCode,
            EvidenceUrl = v.EvidenceUrl,
            Notes = v.Notes,
            Status = v.Status,
            ReviewedByStaffId = v.ReviewedByStaffId,
            ReviewerNotes = v.ReviewerNotes,
            ReviewedAt = v.ReviewedAt,
            CreatedAt = v.CreatedAt,
            UpdatedAt = v.UpdatedAt
        };
    }
}
