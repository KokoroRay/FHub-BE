using AutoMapper;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Interfaces;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.Verifications;

/// <summary>
/// Command: Admin processes a manual account verification request — APPROVED or REJECTED.
/// </summary>
public sealed record ProcessVerificationRequestCommand(
    long ManualVerificationRequestId,
    long ReviewerAccountId,
    string Status,
    string? ReviewNote) : IRequest<ManualVerificationRequestDto>;

public sealed class ProcessVerificationRequestHandler
    : IRequestHandler<ProcessVerificationRequestCommand, ManualVerificationRequestDto>
{
    private static readonly HashSet<string> AllowedStatuses =
        new(StringComparer.OrdinalIgnoreCase) { "APPROVED", "REJECTED" };

    private readonly IVerificationRequestRepository _requestRepository;
    private readonly IGovernanceAccountRepository _accountRepository;
    private readonly IMapper _mapper;

    public ProcessVerificationRequestHandler(
        IVerificationRequestRepository requestRepository,
        IGovernanceAccountRepository accountRepository,
        IMapper mapper)
    {
        _requestRepository = requestRepository;
        _accountRepository = accountRepository;
        _mapper = mapper;
    }

    public async Task<ManualVerificationRequestDto> Handle(
        ProcessVerificationRequestCommand request,
        CancellationToken cancellationToken)
    {
        if (!AllowedStatuses.Contains(request.Status))
            throw new ArgumentException($"Status '{request.Status}' is invalid. Allowed: APPROVED, REJECTED.");

        var verificationRequest = await _requestRepository.GetByIdAsync(
            request.ManualVerificationRequestId, cancellationToken)
            ?? await _requestRepository.GetPendingByAccountIdAsync(
                request.ManualVerificationRequestId, cancellationToken)
            ?? throw new VerificationRequestNotFoundException(request.ManualVerificationRequestId);

        // Guard: already processed
        if (!verificationRequest.Status.Equals("PENDING", StringComparison.OrdinalIgnoreCase))
            throw new ConflictException(
                $"Verification request '{request.ManualVerificationRequestId}' has already been processed (current status: {verificationRequest.Status}).");

        // Validate reviewer exists (by GovernanceAccountId or StaffId)
        var reviewer = await _accountRepository.GetByIdAsync(request.ReviewerAccountId, cancellationToken)
            ?? await _accountRepository.GetByStaffIdAsync(request.ReviewerAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.ReviewerAccountId);

        verificationRequest.Status = request.Status.ToUpperInvariant();
        verificationRequest.ReviewNote = request.ReviewNote;
        verificationRequest.ReviewerAccountId = reviewer.GovernanceAccountId;
        verificationRequest.ReviewedAt = DateTime.UtcNow;

        await _requestRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<ManualVerificationRequestDto>(verificationRequest);
    }
}
