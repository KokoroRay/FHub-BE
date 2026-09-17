using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Governance.Application.DTOs;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Interfaces;

namespace Governance.Application.Features.Verifications.Queries;

public record GetVerificationRequestsQuery(VerificationFilterQuery Query) : IRequest<PagedResult<VerificationRequestDto>>;

public class GetVerificationRequestsQueryHandler : IRequestHandler<GetVerificationRequestsQuery, PagedResult<VerificationRequestDto>>
{
    private readonly IGovernanceDbContext _context;

    public GetVerificationRequestsQueryHandler(IGovernanceDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<VerificationRequestDto>> Handle(GetVerificationRequestsQuery request, CancellationToken cancellationToken)
    {
        var dbQuery = _context.AccountVerificationRequests.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Query.Status))
        {
            dbQuery = dbQuery.Where(v => v.Status == request.Query.Status);
        }

        if (!string.IsNullOrWhiteSpace(request.Query.TargetRole))
        {
            dbQuery = dbQuery.Where(v => v.TargetRole == request.Query.TargetRole);
        }

        if (!string.IsNullOrWhiteSpace(request.Query.Keyword))
        {
            var kw = request.Query.Keyword.Trim().ToLower();
            dbQuery = dbQuery.Where(v =>
                v.FullName.ToLower().Contains(kw) ||
                (v.StudentCode != null && v.StudentCode.ToLower().Contains(kw)) ||
                (v.PersonalEmail != null && v.PersonalEmail.ToLower().Contains(kw)));
        }

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        var pageNumber = request.Query.PageNumber > 0 ? request.Query.PageNumber : 1;
        var pageSize = request.Query.PageSize > 0 ? request.Query.PageSize : 20;

        var items = await dbQuery
            .OrderByDescending(v => v.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(v => new VerificationRequestDto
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
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<VerificationRequestDto>(items, totalCount, pageNumber, pageSize);
    }
}
