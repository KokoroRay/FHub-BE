using AutoMapper;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.Verifications;

/// <summary>
/// Command: Student nộp yêu cầu xác minh tài khoản thủ công.
/// Cho phép đính kèm mã sinh viên, URL bằng chứng và lý do yêu cầu.
/// Trả về 409 nếu đã có yêu cầu PENDING chưa được xử lý.
/// </summary>
public sealed record SubmitVerificationRequestCommand(
    long RequesterAccountId,
    string VerificationType,
    string? StudentCode,
    string? EvidenceUrl,
    string? RequestReason
) : IRequest<ManualVerificationRequestDto>;

public sealed class SubmitVerificationRequestHandler
    : IRequestHandler<SubmitVerificationRequestCommand, ManualVerificationRequestDto>
{
    private static readonly HashSet<string> AllowedTypes =
        new(StringComparer.OrdinalIgnoreCase) { "STUDENT_ID", "ORGANIZATION", "PROFESSIONAL" };

    private readonly IVerificationRequestRepository _requestRepository;
    private readonly IGovernanceAccountRepository _accountRepository;
    private readonly IMapper _mapper;

    public SubmitVerificationRequestHandler(
        IVerificationRequestRepository requestRepository,
        IGovernanceAccountRepository accountRepository,
        IMapper mapper)
    {
        _requestRepository = requestRepository;
        _accountRepository = accountRepository;
        _mapper = mapper;
    }

    public async Task<ManualVerificationRequestDto> Handle(
        SubmitVerificationRequestCommand request,
        CancellationToken cancellationToken)
    {
        // Kiểm tra VerificationType hợp lệ
        if (!AllowedTypes.Contains(request.VerificationType))
            throw new ArgumentException(
                $"VerificationType '{request.VerificationType}' is invalid. " +
                $"Allowed: {string.Join(", ", AllowedTypes)}.");

        // Kiểm tra tài khoản người nộp tồn tại
        var requesterAccount = await _accountRepository.GetByIdAsync(request.RequesterAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.RequesterAccountId);

        // Kiểm tra StudentCode bắt buộc khi VerificationType là STUDENT_ID
        if (request.VerificationType.Equals("STUDENT_ID", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(request.StudentCode))
            throw new ArgumentException("StudentCode is required when VerificationType is STUDENT_ID.");

        // Guard: chỉ được có 1 yêu cầu PENDING tại một thời điểm
        var pending = await _requestRepository.GetPendingByAccountIdAsync(
            request.RequesterAccountId, cancellationToken);
        if (pending is not null)
            throw new ConflictException(
                "You already have a pending verification request. " +
                "Please wait for it to be reviewed before submitting a new one.");

        var verificationRequest = new ManualVerificationRequest
        {
            RequesterAccountId = requesterAccount.GovernanceAccountId,
            VerificationType = request.VerificationType.ToUpperInvariant(),
            StudentCode = request.StudentCode?.Trim(),
            EvidenceUrl = request.EvidenceUrl?.Trim(),
            RequestReason = request.RequestReason?.Trim(),
            Status = "PENDING",
            SubmittedAt = DateTime.UtcNow
        };

        await _requestRepository.AddAsync(verificationRequest, cancellationToken);
        await _requestRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<ManualVerificationRequestDto>(verificationRequest);
    }
}
