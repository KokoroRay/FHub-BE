using AutoMapper;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.Verifications;

/// <summary>
/// Command: Học sinh nộp yêu cầu xác minh tài khoản (thủ công).
/// Yêu cầu có thể đính kèm mã sinh viên (StudentCode), URL ảnh bằng chứng (EvidenceUrl) và lý do (RequestReason).
/// Trả về lỗi 409 (Conflict) nếu người dùng đang có một yêu cầu PENDING chờ xử lý.
/// </summary>
public sealed record SubmitVerificationRequestCommand(
    long RequesterUserId,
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
        // ── Bước 1: Kiểm tra loại xác minh hợp lệ ─────────────────────────────
        if (!AllowedTypes.Contains(request.VerificationType))
            throw new ArgumentException(
                $"Loại xác minh '{request.VerificationType}' không hợp lệ. " +
                $"Chỉ cho phép các loại: {string.Join(", ", AllowedTypes)}.");

        // ── Bước 2: Ràng buộc logic nghiệp vụ ────────────────────────────────
        // Bắt buộc phải cung cấp mã sinh viên khi loại xác minh là STUDENT_ID
        if (request.VerificationType.Equals("STUDENT_ID", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(request.StudentCode))
            throw new ArgumentException("Bắt buộc phải nhập Mã sinh viên (StudentCode) khi loại xác minh là STUDENT_ID.");

        // Guard: Mỗi người dùng chỉ được phép có 1 yêu cầu ở trạng thái PENDING
        var pending = await _requestRepository.GetPendingByAccountIdAsync(
            request.RequesterUserId, cancellationToken);
        if (pending is not null)
            throw new ConflictException(
                "Bạn đang có một yêu cầu xác minh chờ xử lý. " +
                "Vui lòng đợi quản trị viên duyệt yêu cầu cũ trước khi gửi yêu cầu mới.");

        // ── Bước 3: Lưu yêu cầu vào Database ─────────────────────────────────
        var verificationRequest = new ManualVerificationRequest
        {
            RequesterUserId = request.RequesterUserId,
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
