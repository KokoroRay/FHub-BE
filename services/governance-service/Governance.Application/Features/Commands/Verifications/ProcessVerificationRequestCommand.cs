using AutoMapper;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Interfaces;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.Verifications;

// Lệnh xét duyệt (APPROVED hoặc REJECTED) yêu cầu xác minh tài khoản thủ công.
public sealed record ProcessVerificationRequestCommand(
    long ManualVerificationRequestId,
    long ReviewerAccountId,
    string Status,
    string? ReviewNote) : IRequest<ManualVerificationRequestDto>;

// Handler xử lý duyệt hoặc từ chối yêu cầu xác minh thủ công.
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
        // Bước 1: Kiểm tra trạng thái xét duyệt hợp lệ
        if (!AllowedStatuses.Contains(request.Status))
            throw new ArgumentException($"Status '{request.Status}' is invalid. Allowed: APPROVED, REJECTED.");

        // Bước 2: Tải yêu cầu xác minh theo ID hoặc yêu cầu đang chờ theo tài khoản
        var verificationRequest = await _requestRepository.GetByIdAsync(
            request.ManualVerificationRequestId, cancellationToken)
            ?? await _requestRepository.GetPendingByAccountIdAsync(
                request.ManualVerificationRequestId, cancellationToken)
            ?? throw new VerificationRequestNotFoundException(request.ManualVerificationRequestId);

        // Chặn xử lý lại yêu cầu không còn ở trạng thái PENDING
        if (!verificationRequest.Status.Equals("PENDING", StringComparison.OrdinalIgnoreCase))
            throw new ConflictException(
                $"Verification request '{request.ManualVerificationRequestId}' has already been processed (current status: {verificationRequest.Status}).");

        // Bước 3: Kiểm tra tài khoản người xét duyệt tồn tại (theo GovernanceAccountId hoặc StaffId)
        var reviewer = await _accountRepository.GetByIdAsync(request.ReviewerAccountId, cancellationToken)
            ?? await _accountRepository.GetByStaffIdAsync(request.ReviewerAccountId, cancellationToken)
            ?? throw new GovernanceAccountNotFoundException(request.ReviewerAccountId);

        // Bước 4: Cập nhật kết quả xét duyệt và lưu xuống CSDL
        verificationRequest.Status = request.Status.ToUpperInvariant();
        verificationRequest.ReviewNote = request.ReviewNote;
        verificationRequest.ReviewerAccountId = reviewer.GovernanceAccountId;
        verificationRequest.ReviewedAt = DateTime.UtcNow;

        await _requestRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<ManualVerificationRequestDto>(verificationRequest);
    }
}
