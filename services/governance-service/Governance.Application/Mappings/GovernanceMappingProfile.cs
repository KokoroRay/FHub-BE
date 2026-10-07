using AutoMapper;
using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.DTOs.Verifications;
using Governance.Domain.Entities;

namespace Governance.Application.Mappings;

public sealed class GovernanceMappingProfile : Profile
{
    public GovernanceMappingProfile()
    {
        // GovernanceAccount -> GovernanceAccountDto
        CreateMap<GovernanceAccount, GovernanceAccountDto>();

        // GovernanceAccount -> GovernanceAccountDetailDto
        CreateMap<GovernanceAccount, GovernanceAccountDetailDto>()
            .ForMember(d => d.ActionHistory,
                o => o.MapFrom(s => s.PerformedGovernanceActions))
            .ForMember(d => d.VerificationRequests,
                o => o.MapFrom(s => s.ReviewedVerificationRequests));

        // GovernanceAction -> GovernanceActionSummaryDto
        CreateMap<GovernanceAction, GovernanceActionSummaryDto>();

        // GovernanceAction -> GovernanceActionDto
        CreateMap<GovernanceAction, GovernanceActionDto>()
            .ForMember(d => d.TargetAccountId,
                o => o.MapFrom(s => s.TargetAccountId ?? 0));

        // ManualVerificationRequest -> VerificationRequestSummaryDto
        CreateMap<ManualVerificationRequest, VerificationRequestSummaryDto>();

        // ManualVerificationRequest -> ManualVerificationRequestDto
        CreateMap<ManualVerificationRequest, ManualVerificationRequestDto>();

        // SupportTicket mappings
        CreateMap<SupportTicket, Governance.Application.DTOs.SupportTickets.SupportTicketDto>();
        CreateMap<SupportTicketMessage, Governance.Application.DTOs.SupportTickets.SupportTicketMessageDto>();
        CreateMap<SupportTicket, Governance.Application.DTOs.SupportTickets.SupportTicketDetailDto>();

        // AuditLog mappings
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
