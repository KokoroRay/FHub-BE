# Summary

|||
|:---|:---|
| Generated on: | 30/10/2026 - 23:08:03 |
| Coverage date: | 30/10/2026 - 22:49:00 |
| Parser: | Cobertura |
| Assemblies: | 5 |
| Classes: | 136 |
| Files: | 96 |
| **Line coverage:** | 58.7% (2358 of 4015) |
| Covered lines: | 2358 |
| Uncovered lines: | 1657 |
| Coverable lines: | 4015 |
| Total lines: | 6879 |
| **Branch coverage:** | 33.9% (346 of 1018) |
| Covered branches: | 346 |
| Total branches: | 1018 |
| **Method coverage:** | [Feature is only available for sponsors](https://reportgenerator.io/pro) |

# Risk Hotspots

| **Assembly** | **Class** | **Method** | **Crap Score** | **Cyclomatic complexity** |
|:---|:---|:---|---:|---:|
| Governance.Infrastructure | Governance.Infrastructure.Persistence.Repositories.CommunityModerationRepository | GetContentListAsync() | 3422 | 58 || Governance.Infrastructure | Governance.Infrastructure.Persistence.Repositories.CommunityModerationRepository | GetContentDetailAsync() | 1190 | 34 || FHub.Messaging | FHub.Messaging.KafkaService<T> | Consume() | 930 | 30 || Governance.Infrastructure | Governance.Infrastructure.Messaging.IntegrationEventHandler | HandleAsync() | 812 | 28 || Governance.Infrastructure | Governance.Infrastructure.Persistence.Repositories.ContentReportRepository | FetchReportedContentPreviewAsync() | 812 | 28 || Governance.Infrastructure | Governance.Infrastructure.Persistence.Repositories.ContentReportRepository | ApplyContentModerationActionAsync() | 600 | 24 || Governance.API | Governance.API.Controllers.ManualVerificationsController | Process() | 420 | 20 || FHub.Messaging | FHub.Messaging.EventStore | Bootstrap() | 342 | 18 || FHub.Messaging | FHub.Messaging.KafkaService<T> | Publish() | 342 | 18 || FHub.Messaging | FHub.Messaging.ProjectionStore | Apply() | 342 | 18 || Governance.API | Governance.API.EnvLoader | LoadFile(...) | 342 | 18 || Governance.Infrastructure | Governance.Infrastructure.Persistence.Repositories.ContentReportRepository | ListAsync() | 342 | 18 || Governance.API | Governance.API.Controllers.GovernanceAccountsController | GetActorAccountId() | 272 | 16 || Governance.Application | Governance.Application.Behaviors.ValidationBehavior<T1, T2> | Handle() | 272 | 16 || Governance.Infrastructure | Governance.Infrastructure.Persistence.Repositories.CommunityModerationRepository | ContentExists() | 272 | 16 || Governance.Infrastructure | Governance.Infrastructure.Persistence.Repositories.CommunityModerationRepository | PinUnpinDiscussionAsync() | 272 | 16 || FHub.Messaging | FHub.Messaging.EventStore | Snapshot() | 210 | 14 || Governance.Application | Governance.Application.Features.Commands.Verifications.SubmitVerificationRequestHandler | Handle() | 210 | 14 || Governance.Infrastructure | Governance.Infrastructure.Persistence.Repositories.CommunityModerationRepository | HideUnhideContentAsync() | 210 | 14 || Governance.Infrastructure | Governance.Infrastructure.Persistence.Repositories.CommunityModerationRepository | LockUnlockDiscussionAsync() | 210 | 14 || FHub.Messaging | FHub.Messaging.IntegrationEvent | get_DeletedAt() | 156 | 12 || Governance.Infrastructure | Governance.Infrastructure.DependencyInjection | AddInfrastructureServices(...) | 156 | 12 || FHub.Messaging | FHub.Messaging.IntegrationDbContext | SaveChangesAsync() | 143 | 14 || FHub.Messaging | FHub.Messaging.EventStore | Initialize() | 110 | 10 || Governance.API | Governance.API.Controllers.ManualVerificationsController | Submit() | 110 | 10 || FHub.Messaging | FHub.Messaging.IntegrationDbContext | EnqueueCommand() | 72 | 8 || Governance.API | Governance.API.Middlewares.ExceptionHandlingMiddleware | HandleExceptionAsync(...) | 72 | 8 || FHub.Messaging | FHub.Messaging.EventStore | ExportedTables(...) | 42 | 6 || FHub.Messaging | FHub.Messaging.IntegrationEvent | get_Active() | 42 | 6 || FHub.Messaging | FHub.Messaging.Sql | Execute() | 42 | 6 || FHub.Messaging | FHub.Messaging.Sql | Scalar() | 42 | 6 || Governance.Application | Governance.Application.Features.Queries.Dashboard.GetAdminDashboardStatsQueryHandler | FormatTimeAgo(...) | 42 | 6 || Governance.Application | Governance.Application.Features.Commands.Reports.ProcessContentReportCommandHandler | Handle() | 33 | 32 || Governance.Application | Governance.Application.Features.Commands.SupportTickets.UpdateSupportTicketStatusCommandHandler | Handle() | 22 | 22 || Governance.Application | Governance.Application.Features.Commands.SupportTickets.UpdateOwnSupportTicketStatusCommandHandler | Handle() | 18 | 18 || Governance.API | Governance.API.Controllers.StudentSupportTicketsController | TryGetStudentUserId(...) | 18 | 16 || Governance.API | Governance.API.Controllers.SupportTicketsController | TryGetActorAccountId(...) | 16 | 16 || Governance.Application | Governance.Application.Features.Queries.AuditLogs.ExportSystemLogsHandler | Handle() | 16 | 16 || Governance.Application | Governance.Application.Validators.SupportTickets.SupportTicketTextRules | NotContainInvisibleOrInvalidCharacters(...) | 20 | 16 |
# Coverage

| **Name** | **Covered** | **Uncovered** | **Coverable** | **Total** | **Line coverage** | **Covered** | **Total** | **Branch coverage** |
|:---|---:|---:|---:|---:|---:|---:|---:|---:|
| **FHub.Messaging** | **5** | **299** | **304** | **746** | **1.6%** | **2** | **186** | **1%** |
| FHub.Messaging.EventStore | 0 | 89 | 89 | 109 | 0% | 0 | 48 | 0% |
| FHub.Messaging.IntegrationDbContext | 5 | 37 | 42 | 58 | 11.9% | 2 | 34 | 5.8% |
| FHub.Messaging.IntegrationEvent | 0 | 17 | 17 | 58 | 0% | 0 | 18 | 0% |
| FHub.Messaging.IntegrationRegistration | 0 | 8 | 8 | 138 | 0% | 0 | 2 | 0% |
| FHub.Messaging.KafkaService<T> | 0 | 96 | 96 | 138 | 0% | 0 | 48 | 0% |
| FHub.Messaging.KafkaSettings | 0 | 1 | 1 | 138 | 0% | 0 | 0 |  |
| FHub.Messaging.ProjectionStore | 0 | 35 | 35 | 49 | 0% | 0 | 22 | 0% |
| FHub.Messaging.Sql | 0 | 16 | 16 | 58 | 0% | 0 | 14 | 0% |
| **Governance.API** | **222** | **338** | **560** | **1946** | **39.6%** | **51** | **158** | **32.2%** |
| Governance.API.Configurations.DependencyInjection | 0 | 2 | 2 | 19 | 0% | 0 | 0 |  |
| Governance.API.Controllers.AddSupportTicketReplyRequest | 3 | 0 | 3 | 177 | 100% | 0 | 0 |  |
| Governance.API.Controllers.AuditLogsController | 0 | 22 | 22 | 101 | 0% | 0 | 0 |  |
| Governance.API.Controllers.DashboardController | 0 | 10 | 10 | 48 | 0% | 0 | 0 |  |
| Governance.API.Controllers.GovernanceAccountsController | 0 | 55 | 55 | 169 | 0% | 0 | 16 | 0% |
| Governance.API.Controllers.GovernanceController | 0 | 3 | 3 | 14 | 0% | 0 | 0 |  |
| Governance.API.Controllers.ManualVerificationsController | 0 | 79 | 79 | 200 | 0% | 0 | 36 | 0% |
| Governance.API.Controllers.ModerationController | 53 | 0 | 53 | 192 | 100% | 14 | 22 | 63.6% |
| Governance.API.Controllers.ReportsController | 0 | 29 | 29 | 62 | 0% | 0 | 8 | 0% |
| Governance.API.Controllers.StudentSupportTicketsController | 86 | 11 | 97 | 221 | 88.6% | 18 | 26 | 69.2% |
| Governance.API.Controllers.SubmitVerificationRequest | 0 | 6 | 6 | 200 | 0% | 0 | 0 |  |
| Governance.API.Controllers.SupportTicketsController | 79 | 0 | 79 | 177 | 100% | 19 | 20 | 95% |
| Governance.API.Controllers.UpdateSupportTicketStatusRequest | 1 | 0 | 1 | 177 | 100% | 0 | 0 |  |
| Governance.API.EnvLoader | 0 | 39 | 39 | 53 | 0% | 0 | 22 | 0% |
| Governance.API.Middlewares.ExceptionHandlingMiddleware | 0 | 75 | 75 | 116 | 0% | 0 | 8 | 0% |
| Governance.API.Middlewares.JwtMiddleware | 0 | 7 | 7 | 20 | 0% | 0 | 0 |  |
| **Governance.Application** | **1648** | **163** | **1811** | **6271** | **90.9%** | **266** | **368** | **72.2%** |
| Governance.Application.Behaviors.ValidationBehavior<T1, T2> | 0 | 22 | 22 | 49 | 0% | 0 | 16 | 0% |
| Governance.Application.DependencyInjection | 0 | 12 | 12 | 35 | 0% | 0 | 0 |  |
| Governance.Application.Features.Commands.CreateGovernanceCommand | 0 | 1 | 1 | 3 | 0% | 0 | 0 |  |
| Governance.Application.Features.Commands.GovernanceAccounts.CreateGovernanceActionCommand | 6 | 0 | 6 | 89 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.GovernanceAccounts.CreateGovernanceActionHandler | 45 | 0 | 45 | 89 | 100% | 11 | 12 | 91.6% |
| Governance.Application.Features.Commands.GovernanceAccounts.UpdateGovernanceAccountRoleCommand | 4 | 0 | 4 | 92 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.GovernanceAccounts.UpdateGovernanceAccountRoleHandler | 52 | 8 | 60 | 92 | 86.6% | 9 | 14 | 64.2% |
| Governance.Application.Features.Commands.GovernanceAccounts.WipeUserAccountCommand | 4 | 0 | 4 | 63 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.GovernanceAccounts.WipeUserAccountHandler | 31 | 0 | 31 | 63 | 100% | 6 | 6 | 100% |
| Governance.Application.Features.Commands.Moderation.HideUnhideContentCommand | 7 | 0 | 7 | 178 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.Moderation.IssueWarningToUserCommand | 6 | 0 | 6 | 178 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.Moderation.LockUnlockDiscussionCommand | 6 | 0 | 6 | 178 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.Moderation.ModerationCommandHandlers | 104 | 0 | 104 | 178 | 100% | 26 | 26 | 100% |
| Governance.Application.Features.Commands.Moderation.PinUnpinDiscussionCommand | 7 | 0 | 7 | 178 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.Reports.ProcessContentReportCommand | 11 | 0 | 11 | 168 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.Reports.ProcessContentReportCommandHandler | 109 | 11 | 120 | 168 | 90.8% | 28 | 32 | 87.5% |
| Governance.Application.Features.Commands.SupportTickets.AddOwnSupportTicketReplyCommand | 4 | 0 | 4 | 84 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.SupportTickets.AddOwnSupportTicketReplyCommandHandler | 41 | 0 | 41 | 84 | 100% | 11 | 12 | 91.6% |
| Governance.Application.Features.Commands.SupportTickets.AddSupportTicketReplyCommand | 5 | 0 | 5 | 85 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.SupportTickets.AddSupportTicketReplyCommandHandler | 45 | 0 | 45 | 85 | 100% | 11 | 12 | 91.6% |
| Governance.Application.Features.Commands.SupportTickets.CreateSupportTicketCommand | 5 | 0 | 5 | 118 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.SupportTickets.CreateSupportTicketCommandHandler | 63 | 5 | 68 | 118 | 92.6% | 12 | 16 | 75% |
| Governance.Application.Features.Commands.SupportTickets.UpdateOwnSupportTicketStatusCommand | 3 | 0 | 3 | 82 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.SupportTickets.UpdateOwnSupportTicketStatusCommandHandler | 41 | 0 | 41 | 82 | 100% | 16 | 18 | 88.8% |
| Governance.Application.Features.Commands.SupportTickets.UpdateSupportTicketStatusCommand | 3 | 0 | 3 | 73 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.SupportTickets.UpdateSupportTicketStatusCommandHandler | 40 | 0 | 40 | 73 | 100% | 19 | 22 | 86.3% |
| Governance.Application.Features.Commands.Verifications.ProcessVerificationRequestCommand | 5 | 0 | 5 | 70 | 100% | 0 | 0 |  |
| Governance.Application.Features.Commands.Verifications.ProcessVerificationRequestHandler | 32 | 0 | 32 | 70 | 100% | 10 | 12 | 83.3% |
| Governance.Application.Features.Commands.Verifications.SubmitVerificationRequestCommand | 0 | 7 | 7 | 84 | 0% | 0 | 0 |  |
| Governance.Application.Features.Commands.Verifications.SubmitVerificationRequestHandler | 0 | 39 | 39 | 84 | 0% | 0 | 14 | 0% |
| Governance.Application.Features.Queries.AuditLogs.ExportSystemLogsHandler | 69 | 0 | 69 | 114 | 100% | 26 | 26 | 100% |
| Governance.Application.Features.Queries.AuditLogs.ExportSystemLogsQuery | 8 | 0 | 8 | 114 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.AuditLogs.GetAuditLogDetailHandler | 10 | 0 | 10 | 35 | 100% | 2 | 2 | 100% |
| Governance.Application.Features.Queries.AuditLogs.GetAuditLogDetailQuery | 1 | 0 | 1 | 35 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.AuditLogs.GetAuditLogsListHandler | 19 | 0 | 19 | 52 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.AuditLogs.GetAuditLogsListQuery | 9 | 0 | 9 | 52 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.Dashboard.GetAdminDashboardStatsQuery | 3 | 0 | 3 | 169 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.Dashboard.GetAdminDashboardStatsQueryHandler | 100 | 33 | 133 | 169 | 75.1% | 6 | 20 | 30% |
| Governance.Application.Features.Queries.GetGovernanceQuery | 0 | 1 | 1 | 3 | 0% | 0 | 0 |  |
| Governance.Application.Features.Queries.GovernanceAccounts.GetGovernanceAccountByIdHandler | 10 | 0 | 10 | 36 | 100% | 2 | 2 | 100% |
| Governance.Application.Features.Queries.GovernanceAccounts.GetGovernanceAccountByIdQuery | 1 | 0 | 1 | 36 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.GovernanceAccounts.GetGovernanceAccountsListHandler | 15 | 0 | 15 | 45 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.GovernanceAccounts.GetGovernanceAccountsListQuery | 5 | 0 | 5 | 45 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.Moderation.GetCommunityContentDetailQuery | 4 | 0 | 4 | 66 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.Moderation.GetCommunityContentListQuery | 8 | 0 | 8 | 66 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.Moderation.ModerationQueryHandlers | 26 | 0 | 26 | 66 | 100% | 12 | 12 | 100% |
| Governance.Application.Features.Queries.Reports.GetReportQuery | 1 | 0 | 1 | 16 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.Reports.GetReportsQuery | 3 | 4 | 7 | 16 | 42.8% | 0 | 0 |  |
| Governance.Application.Features.Queries.Reports.ReportHandlers | 9 | 0 | 9 | 26 | 100% | 2 | 2 | 100% |
| Governance.Application.Features.Queries.SupportTickets.GetOwnSupportTicketDetailQuery | 2 | 0 | 2 | 54 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.SupportTickets.GetOwnSupportTicketDetailQueryHandler | 22 | 0 | 22 | 54 | 100% | 6 | 6 | 100% |
| Governance.Application.Features.Queries.SupportTickets.GetOwnSupportTicketsListQuery | 7 | 0 | 7 | 58 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.SupportTickets.GetOwnSupportTicketsListQueryHandler | 25 | 0 | 25 | 58 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.SupportTickets.GetSupportTicketDetailQuery | 1 | 0 | 1 | 36 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.SupportTickets.GetSupportTicketDetailQueryHandler | 12 | 0 | 12 | 36 | 100% | 2 | 2 | 100% |
| Governance.Application.Features.Queries.SupportTickets.GetSupportTicketsListQuery | 8 | 0 | 8 | 50 | 100% | 0 | 0 |  |
| Governance.Application.Features.Queries.SupportTickets.GetSupportTicketsListQueryHandler | 19 | 0 | 19 | 50 | 100% | 0 | 0 |  |
| Governance.Application.Interfaces.AuditLogExportParameters | 8 | 0 | 8 | 51 | 100% | 0 | 0 |  |
| Governance.Application.Interfaces.AuditLogFilterParameters | 10 | 0 | 10 | 51 | 100% | 0 | 0 |  |
| Governance.Application.Mappings.GovernanceMappingProfile | 28 | 0 | 28 | 54 | 100% | 0 | 0 |  |
| Governance.Application.Validators.AuditLogs.ExportSystemLogsValidator | 14 | 0 | 14 | 25 | 100% | 5 | 6 | 83.3% |
| Governance.Application.Validators.AuditLogs.GetAuditLogDetailValidator | 6 | 0 | 6 | 14 | 100% | 0 | 0 |  |
| Governance.Application.Validators.AuditLogs.GetAuditLogsListValidator | 12 | 0 | 12 | 22 | 100% | 5 | 6 | 83.3% |
| Governance.Application.Validators.GovernanceAccounts.CreateGovernanceActionValidator | 24 | 0 | 24 | 37 | 100% | 0 | 0 |  |
| Governance.Application.Validators.GovernanceAccounts.GetGovernanceAccountsListValidator | 0 | 13 | 13 | 24 | 0% | 0 | 2 | 0% |
| Governance.Application.Validators.GovernanceAccounts.WipeUserAccountValidator | 14 | 0 | 14 | 24 | 100% | 0 | 0 |  |
| Governance.Application.Validators.Moderation.GetCommunityContentDetailQueryValidator | 9 | 0 | 9 | 137 | 100% | 0 | 0 |  |
| Governance.Application.Validators.Moderation.GetCommunityContentListQueryValidator | 13 | 0 | 13 | 137 | 100% | 0 | 0 |  |
| Governance.Application.Validators.Moderation.HideUnhideContentCommandValidator | 19 | 0 | 19 | 137 | 100% | 0 | 0 |  |
| Governance.Application.Validators.Moderation.IssueWarningToUserCommandValidator | 20 | 0 | 20 | 137 | 100% | 0 | 0 |  |
| Governance.Application.Validators.Moderation.LockUnlockDiscussionCommandValidator | 13 | 0 | 13 | 137 | 100% | 0 | 0 |  |
| Governance.Application.Validators.Moderation.PinUnpinDiscussionCommandValidator | 17 | 0 | 17 | 137 | 100% | 0 | 0 |  |
| Governance.Application.Validators.Reports.GetReportsQueryValidator | 9 | 0 | 9 | 18 | 100% | 0 | 0 |  |
| Governance.Application.Validators.Reports.ProcessContentReportValidator | 41 | 0 | 41 | 58 | 100% | 1 | 2 | 50% |
| Governance.Application.Validators.SupportTickets.AddOwnSupportTicketReplyCommandValidator | 34 | 0 | 34 | 47 | 100% | 0 | 0 |  |
| Governance.Application.Validators.SupportTickets.AddSupportTicketReplyCommandValidator | 29 | 0 | 29 | 47 | 100% | 5 | 8 | 62.5% |
| Governance.Application.Validators.SupportTickets.CreateSupportTicketCommandValidator | 56 | 0 | 56 | 70 | 100% | 0 | 0 |  |
| Governance.Application.Validators.SupportTickets.GetOwnSupportTicketDetailQueryValidator | 7 | 0 | 7 | 17 | 100% | 0 | 0 |  |
| Governance.Application.Validators.SupportTickets.GetOwnSupportTicketsListQueryValidator | 26 | 2 | 28 | 44 | 92.8% | 0 | 0 |  |
| Governance.Application.Validators.SupportTickets.GetSupportTicketDetailQueryValidator | 5 | 0 | 5 | 13 | 100% | 0 | 0 |  |
| Governance.Application.Validators.SupportTickets.GetSupportTicketsListQueryValidator | 45 | 0 | 45 | 68 | 100% | 2 | 4 | 50% |
| Governance.Application.Validators.SupportTickets.SupportTicketTextRules | 54 | 5 | 59 | 114 | 91.5% | 25 | 50 | 50% |
| Governance.Application.Validators.SupportTickets.UpdateOwnSupportTicketStatusCommandValidator | 15 | 0 | 15 | 27 | 100% | 0 | 0 |  |
| Governance.Application.Validators.SupportTickets.UpdateSupportTicketStatusCommandValidator | 25 | 0 | 25 | 43 | 100% | 6 | 6 | 100% |
| Governance.Application.Validators.Verifications.ProcessVerificationRequestValidator | 19 | 0 | 19 | 31 | 100% | 0 | 0 |  |
| **Governance.Domain** | **157** | **12** | **169** | **440** | **92.8%** | **0** | **0** | **** |
| Governance.Domain.Constants.SupportTicketConstants | 27 | 0 | 27 | 105 | 100% | 0 | 0 |  |
| Governance.Domain.Entities.AuditLog | 13 | 0 | 13 | 27 | 100% | 0 | 0 |  |
| Governance.Domain.Entities.ContentReport | 13 | 5 | 18 | 38 | 72.2% | 0 | 0 |  |
| Governance.Domain.Entities.GovernanceAccount | 13 | 0 | 13 | 30 | 100% | 0 | 0 |  |
| Governance.Domain.Entities.GovernanceAction | 16 | 1 | 17 | 36 | 94.1% | 0 | 0 |  |
| Governance.Domain.Entities.ManualVerificationRequest | 15 | 1 | 16 | 35 | 93.7% | 0 | 0 |  |
| Governance.Domain.Entities.SupportTicket | 17 | 2 | 19 | 39 | 89.4% | 0 | 0 |  |
| Governance.Domain.Entities.SupportTicketMessage | 13 | 0 | 13 | 27 | 100% | 0 | 0 |  |
| Governance.Domain.Events.GovernanceCreatedEvent | 0 | 1 | 1 | 3 | 0% | 0 | 0 |  |
| Governance.Domain.Exceptions.AuditLogNotFoundException | 3 | 0 | 3 | 12 | 100% | 0 | 0 |  |
| Governance.Domain.Exceptions.ConflictException | 3 | 0 | 3 | 12 | 100% | 0 | 0 |  |
| Governance.Domain.Exceptions.GovernanceAccountNotFoundException | 3 | 0 | 3 | 12 | 100% | 0 | 0 |  |
| Governance.Domain.Exceptions.GovernanceException | 1 | 0 | 1 | 8 | 100% | 0 | 0 |  |
| Governance.Domain.Exceptions.GovernanceValidationException | 11 | 1 | 12 | 24 | 91.6% | 0 | 0 |  |
| Governance.Domain.Exceptions.NotFoundException | 6 | 0 | 6 | 17 | 100% | 0 | 0 |  |
| Governance.Domain.Exceptions.VerificationRequestNotFoundException | 3 | 0 | 3 | 12 | 100% | 0 | 0 |  |
| Governance.Domain.ValueObjects.GovernanceValueObject | 0 | 1 | 1 | 3 | 0% | 0 | 0 |  |
| **Governance.Infrastructure** | **326** | **845** | **1171** | **1617** | **27.8%** | **27** | **306** | **8.8%** |
| Governance.Infrastructure.DependencyInjection | 0 | 24 | 24 | 47 | 0% | 0 | 12 | 0% |
| Governance.Infrastructure.Messaging.IntegrationEventHandler | 0 | 14 | 14 | 23 | 0% | 0 | 28 | 0% |
| Governance.Infrastructure.Persistence.Context.GovernanceDbContext | 161 | 1 | 162 | 180 | 99.3% | 0 | 0 |  |
| Governance.Infrastructure.Persistence.Repositories.AuditLogRepository | 51 | 41 | 92 | 139 | 55.4% | 13 | 22 | 59% |
| Governance.Infrastructure.Persistence.Repositories.CommunityModerationRepository | 0 | 552 | 552 | 682 | 0% | 0 | 154 | 0% |
| Governance.Infrastructure.Persistence.Repositories.ContentReportRepository | 0 | 165 | 165 | 224 | 0% | 0 | 72 | 0% |
| Governance.Infrastructure.Persistence.Repositories.GovernanceAccountRepository | 26 | 2 | 28 | 64 | 92.8% | 2 | 2 | 100% |
| Governance.Infrastructure.Persistence.Repositories.GovernanceActionRepository | 6 | 0 | 6 | 25 | 100% | 0 | 0 |  |
| Governance.Infrastructure.Persistence.Repositories.SupportTicketRepository | 55 | 46 | 101 | 170 | 54.4% | 9 | 12 | 75% |
| Governance.Infrastructure.Persistence.Repositories.VerificationRequestRepository | 27 | 0 | 27 | 63 | 100% | 3 | 4 | 75% |

