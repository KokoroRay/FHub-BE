using MediatR;
using Identity.Application.DTOs.Auth;
using Identity.Application.DTOs.Common;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Queries.Auth.GetActiveSessionsAndDevices;

// Truy vấn danh sách phiên đăng nhập và thông tin thiết bị liên kết (có phân trang).
public sealed record GetActiveSessionsAndDevicesQuery(
    long CurrentUserId,
    IEnumerable<string> CurrentUserRoles,
    long? TargetUserId = null,
    long? CurrentSessionId = null,
    bool ActiveOnly = true,
    int PageNumber = 1,
    int PageSize = 20
) : IRequest<ApiResponse<PagedResult<UserSessionDto>>>;

// Handler xử lý truy vấn phiên đăng nhập và thiết bị của người dùng (Admin có thể xem hộ người khác).
public sealed class GetActiveSessionsAndDevicesQueryHandler : IRequestHandler<GetActiveSessionsAndDevicesQuery, ApiResponse<PagedResult<UserSessionDto>>>
{
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IUserDeviceRepository _deviceRepository;
    private readonly IUserRepository _userRepository;

    public GetActiveSessionsAndDevicesQueryHandler(
        IUserSessionRepository sessionRepository,
        IUserDeviceRepository deviceRepository,
        IUserRepository userRepository)
    {
        _sessionRepository = sessionRepository;
        _deviceRepository = deviceRepository;
        _userRepository = userRepository;
    }

    public async Task<ApiResponse<PagedResult<UserSessionDto>>> Handle(GetActiveSessionsAndDevicesQuery request, CancellationToken cancellationToken)
    {
        // Xác định UserId mục tiêu và kiểm tra quyền Admin nếu xem phiên của người dùng khác
        var effectiveUserId = request.CurrentUserId;

        if (request.TargetUserId.HasValue && request.TargetUserId.Value > 0 && request.TargetUserId.Value != request.CurrentUserId)
        {
            var isAdmin = request.CurrentUserRoles.Any(r => r.Equals(RoleConstants.Admin, StringComparison.OrdinalIgnoreCase));
            if (!isAdmin)
            {
                throw new ForbiddenException("Only administrators can view active sessions and devices of other users.");
            }
            effectiveUserId = request.TargetUserId.Value;
        }

        // Kiểm tra tài khoản tồn tại và chưa bị xóa mềm
        var user = await _userRepository.GetByIdAsync(effectiveUserId, cancellationToken);
        if (user == null || user.DeletedAt != null)
        {
            throw new NotFoundException("User", effectiveUserId);
        }

        // Lấy danh sách phiên đăng nhập theo trang
        var (sessions, totalCount) = await _sessionRepository.GetSessionsPagedAsync(
            effectiveUserId,
            request.ActiveOnly,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        // Nạp thông tin thiết bị tương ứng cho từng phiên đăng nhập
        var deviceIds = sessions
            .Where(s => s.DeviceId.HasValue)
            .Select(s => s.DeviceId!.Value)
            .Distinct()
            .ToList();
        var devices = new Dictionary<long, UserDeviceDto>();

        foreach (var devId in deviceIds)
        {
            var dev = await _deviceRepository.GetByIdAsync(devId, cancellationToken);
            if (dev != null)
            {
                devices[devId] = new UserDeviceDto
                {
                    DeviceId = dev.DeviceId,
                    DeviceFingerprint = dev.DeviceFingerprint,
                    DeviceName = dev.DeviceName,
                    DeviceType = dev.DeviceType,
                    OperatingSystem = dev.OperatingSystem,
                    Browser = dev.Browser,
                    IsTrusted = dev.IsTrusted,
                    FirstSeenAt = dev.FirstSeenAt,
                    LastSeenAt = dev.LastSeenAt,
                    IsRevoked = dev.RevokedAt != null
                };
            }
        }

        // Ánh xạ sang DTO và đánh dấu phiên hiện tại
        var sessionDtos = sessions.Select(s => new UserSessionDto
        {
            SessionId = s.SessionId,
            UserId = s.UserId,
            StaffId = s.StaffId,
            DeviceId = s.DeviceId,
            IpAddress = s.IpAddress,
            UserAgent = s.UserAgent,
            CreatedAt = s.CreatedAt,
            LastActiveAt = s.LastActiveAt,
            RefreshTokenExpiresAt = s.RefreshTokenExpiresAt,
            IsActive = s.IsActive(),
            IsCurrentSession = request.CurrentSessionId.HasValue && s.SessionId == request.CurrentSessionId.Value,
            RevokedAt = s.RevokedAt,
            RevokeReason = s.RevokeReason,
            Device = s.DeviceId.HasValue && devices.TryGetValue(s.DeviceId.Value, out var d) ? d : null
        }).ToList();

        var pagedResult = PagedResult<UserSessionDto>.Create(
            sessionDtos,
            totalCount,
            request.PageNumber,
            request.PageSize);

        return ApiResponse<PagedResult<UserSessionDto>>.Ok(pagedResult);
    }
}
