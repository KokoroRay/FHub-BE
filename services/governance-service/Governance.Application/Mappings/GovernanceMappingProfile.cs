using AutoMapper;
using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.DTOs.Verifications;
using Governance.Domain.Entities;

namespace Governance.Application.Mappings;

// Cấu hình ánh xạ AutoMapper giữa các entity tầng Domain và DTO tầng Application.
public sealed class GovernanceMappingProfile : Profile
{
    public GovernanceMappingProfile()
    {
        // Ánh xạ tài khoản quản trị sang DTO danh sách
        CreateMap<GovernanceAccount, GovernanceAccountDto>();

        // Ánh xạ tài khoản quản trị sang DTO chi tiết kèm lịch sử thao tác và yêu cầu xác minh
        CreateMap<GovernanceAccount, GovernanceAccountDetailDto>()
            .ForMember(d => d.ActionHistory,
                o => o.MapFrom(s => s.PerformedGovernanceActions))
            .ForMember(d => d.VerificationRequests,
                o => o.MapFrom(s => s.ReviewedVerificationRequests));

        // Ánh xạ hành động quản trị sang DTO tóm tắt
        CreateMap<GovernanceAction, GovernanceActionSummaryDto>();

        // Ánh xạ hành động quản trị sang DTO đầy đủ
        CreateMap<GovernanceAction, GovernanceActionDto>()
            .ForMember(d => d.TargetAccountId,
                o => o.MapFrom(s => s.TargetAccountId ?? 0));

        // Ánh xạ yêu cầu xác minh thủ công sang DTO tóm tắt và DTO đầy đủ
        CreateMap<ManualVerificationRequest, VerificationRequestSummaryDto>();

        CreateMap<ManualVerificationRequest, ManualVerificationRequestDto>();

        // Ánh xạ phiếu hỗ trợ và tin nhắn phiếu hỗ trợ
        CreateMap<SupportTicket, Governance.Application.DTOs.SupportTickets.SupportTicketDto>();
        CreateMap<SupportTicketMessage, Governance.Application.DTOs.SupportTickets.SupportTicketMessageDto>();
        CreateMap<SupportTicket, Governance.Application.DTOs.SupportTickets.SupportTicketDetailDto>();

        // Ánh xạ nhật ký kiểm toán sang DTO danh sách và DTO chi tiết
        CreateMap<AuditLog, Governance.Application.DTOs.AuditLogs.AuditLogDto>()
            .ForMember(d => d.ActorUserId,
                o => o.MapFrom(s => s.ActorAccount != null ? s.ActorAccount.UserId : (long?)null))
            .ForMember(d => d.ActorRole,
                o => o.MapFrom(s => s.ActorAccount != null ? s.ActorAccount.GovernanceRole : null));

        CreateMap<AuditLog, Governance.Application.DTOs.AuditLogs.AuditLogDetailDto>()
            .ForMember(d => d.ActorUserId,
                o => o.MapFrom(s => s.ActorAccount != null ? s.ActorAccount.UserId : (long?)null))
            .ForMember(d => d.ActorRole,
                o => o.MapFrom(s => s.ActorAccount != null ? s.ActorAccount.GovernanceRole : null));
    }
}
