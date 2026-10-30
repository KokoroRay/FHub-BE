# Summary

|||
|:---|:---|
| Generated on: | 30/10/2026 - 23:08:02 |
| Coverage date: | 30/10/2026 - 22:49:01 |
| Parser: | Cobertura |
| Assemblies: | 4 |
| Classes: | 103 |
| Files: | 66 |
| **Line coverage:** | 65% (2846 of 4376) |
| Covered lines: | 2846 |
| Uncovered lines: | 1530 |
| Coverable lines: | 4376 |
| Total lines: | 6516 |
| **Branch coverage:** | 42.9% (542 of 1262) |
| Covered branches: | 542 |
| Total branches: | 1262 |
| **Method coverage:** | [Feature is only available for sponsors](https://reportgenerator.io/pro) |

# Risk Hotspots

| **Assembly** | **Class** | **Method** | **Crap Score** | **Cyclomatic complexity** |
|:---|:---|:---|---:|---:|
| Identity.Infrastructure | Identity.Infrastructure.Security.GoogleTokenValidator | ValidateAsync() | 2352 | 48 || FHub.Messaging | FHub.Messaging.KafkaService<T> | Consume() | 930 | 30 || Identity.Infrastructure | Identity.Infrastructure.Security.SmtpEmailService | SendEmailInternalAsync() | 812 | 28 || Identity.Application | Identity.Application.Features.Commands.ResetPassword.ResetPasswordCommandHandler | Handle() | 535 | 46 || Identity.Infrastructure | Identity.Infrastructure.Persistence.IdentityDataSeeder | SeedUsersAsync() | 420 | 20 || FHub.Messaging | FHub.Messaging.EventStore | Bootstrap() | 342 | 18 || FHub.Messaging | FHub.Messaging.KafkaService<T> | Publish() | 342 | 18 || FHub.Messaging | FHub.Messaging.ProjectionStore | Apply() | 342 | 18 || FHub.Messaging | FHub.Messaging.EventStore | Snapshot() | 210 | 14 || FHub.Messaging | FHub.Messaging.IntegrationDbContext | SaveChangesAsync() | 210 | 14 || Identity.Application | Identity.Application.Features.Commands.ProcessRefreshToken.ProcessRefreshTokenCommandHandler | Handle() | 160 | 36 || FHub.Messaging | FHub.Messaging.IntegrationEvent | get_DeletedAt() | 156 | 12 || Identity.Infrastructure | Identity.Infrastructure.DependencyInjection | AddInfrastructureServices(...) | 156 | 12 || Identity.Application | Identity.Application.Features.Commands.ProcessLegacyEmailLogin.ProcessLegacyEmailLoginCommandHandler | HandleStaffLoginAsync() | 151 | 38 || Identity.Application | Identity.Application.Features.Commands.Staff.UpdateStaffStatus.UpdateStaffStatusCommandHandler | Handle() | 133 | 46 || Identity.Infrastructure | Identity.Infrastructure.Persistence.Repositories.UserRepository | GetUsersPagedAsync() | 112 | 30 || FHub.Messaging | FHub.Messaging.EventStore | Initialize() | 110 | 10 || Identity.Application | Identity.Application.Features.Commands.Staff.UpdateStaff.UpdateStaffCommandHandler | Handle() | 94 | 34 || Identity.Application | Identity.Application.Features.Commands.ProcessLogoutSession.ProcessLogoutSessionCommandHandler | Handle() | 82 | 36 || Identity.Application | Identity.Application.Features.Commands.ProcessGoogleSsoLogin.ProcessGoogleSsoLoginCommandHandler | Handle() | 80 | 40 || FHub.Messaging | FHub.Messaging.IntegrationDbContext | EnqueueCommand() | 72 | 8 || Identity.Domain | Identity.Domain.Entities.AccountDevice | Touch(...) | 72 | 8 || Identity.Infrastructure | Identity.Infrastructure.Persistence.Repositories.StaffRepository | GetStaffPagedAsync() | 64 | 16 || Identity.Application | Identity.Application.Features.Commands.RequestPasswordRecovery.RequestPasswordRecoveryCommandHandler | Handle() | 57 | 18 || Identity.Application | Identity.Application.Features.Commands.ProcessLegacyTwoFactor.ProcessLegacyTwoFactorCommandHandler | Handle() | 50 | 36 || Identity.Application | Identity.Application.Features.Commands.Staff.CreateStaff.CreateStaffCommandHandler | Handle() | 50 | 40 || Identity.Application | Identity.Application.Features.Commands.UpdateUserAccountStatus.UpdateUserAccountStatusCommandHandler | Handle() | 47 | 22 || FHub.Messaging | FHub.Messaging.EventStore | ExportedTables(...) | 42 | 6 || FHub.Messaging | FHub.Messaging.IntegrationEvent | get_Active() | 42 | 6 || FHub.Messaging | FHub.Messaging.Sql | Execute() | 42 | 6 || FHub.Messaging | FHub.Messaging.Sql | Scalar() | 42 | 6 || Identity.Infrastructure | Identity.Infrastructure.Messaging.IntegrationEventHandler | HandleAsync(...) | 42 | 6 || Identity.Infrastructure | Identity.Infrastructure.Security.JwtTokenGenerator | GenerateAccessTokenForStaff(...) | 42 | 6 || Identity.Application | Identity.Application.Features.Commands.ProcessLegacyEmailLogin.ProcessLegacyEmailLoginCommandHandler | HandleUserLoginAsync() | 35 | 32 || Identity.Application | Identity.Application.Features.Commands.Staff.DeleteStaff.DeleteStaffCommandHandler | Handle() | 35 | 24 || Identity.Application | Identity.Application.Features.Commands.RegisterUser.RegisterUserCommandHandler | Handle() | 34 | 34 || Identity.Application | Identity.Application.Features.Commands.DeleteUserAccount.DeleteUserAccountCommandHandler | Handle() | 31 | 20 || Identity.Infrastructure | Identity.Infrastructure.Persistence.Repositories.StaffRepository | BuildCampus(...) | 18 | 18 || Identity.Infrastructure | Identity.Infrastructure.Security.JwtTokenGenerator | .ctor(...) | 18 | 18 || Identity.Application | Identity.Application.Behaviors.ValidationBehavior<T1, T2> | Handle() | 16 | 16 || Identity.Application | Identity.Application.Features.Commands.CreateUser.CreateUserCommandHandler | Handle() | 16 | 16 || Identity.Application | Identity.Application.Features.Commands.RevokeUserRole.RevokeUserRoleCommandHandler | Handle() | 20 | 16 || Identity.Application | Identity.Application.Features.Queries.GetActiveSessionsAndDevices.GetActiveSessionsAndDevicesQueryHandler | Handle() | 16 | 16 || Identity.Domain | Identity.Domain.Entities.User | DetermineAlumniStatus(...) | 16 | 16 || Identity.Infrastructure | Identity.Infrastructure.Persistence.Repositories.StaffRepository | GetStaffDetailAsync() | 16 | 16 || Identity.Infrastructure | Identity.Infrastructure.Persistence.Repositories.UserRepository | GetUserDetailAsync() | 21 | 16 |
# Coverage

| **Name** | **Covered** | **Uncovered** | **Coverable** | **Total** | **Line coverage** | **Covered** | **Total** | **Branch coverage** |
|:---|---:|---:|---:|---:|---:|---:|---:|---:|
| **FHub.Messaging** | **0** | **304** | **304** | **746** | **0%** | **0** | **186** | **0%** |
| FHub.Messaging.EventStore | 0 | 89 | 89 | 109 | 0% | 0 | 48 | 0% |
| FHub.Messaging.IntegrationDbContext | 0 | 42 | 42 | 58 | 0% | 0 | 34 | 0% |
| FHub.Messaging.IntegrationEvent | 0 | 17 | 17 | 58 | 0% | 0 | 18 | 0% |
| FHub.Messaging.IntegrationRegistration | 0 | 8 | 8 | 138 | 0% | 0 | 2 | 0% |
| FHub.Messaging.KafkaService<T> | 0 | 96 | 96 | 138 | 0% | 0 | 48 | 0% |
| FHub.Messaging.KafkaSettings | 0 | 1 | 1 | 138 | 0% | 0 | 0 |  |
| FHub.Messaging.ProjectionStore | 0 | 35 | 35 | 49 | 0% | 0 | 22 | 0% |
| FHub.Messaging.Sql | 0 | 16 | 16 | 58 | 0% | 0 | 14 | 0% |
| **Identity.Application** | **1633** | **435** | **2068** | **5999** | **78.9%** | **369** | **622** | **59.3%** |
| Identity.Application.Behaviors.ValidationBehavior<T1, T2> | 21 | 1 | 22 | 51 | 95.4% | 15 | 16 | 93.7% |
| Identity.Application.DependencyInjection | 0 | 12 | 12 | 26 | 0% | 0 | 0 |  |
| Identity.Application.Features.Commands.AssignUserRole.AssignUserRoleCommand | 4 | 0 | 4 | 9 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.AssignUserRole.AssignUserRoleCommandHandler | 28 | 2 | 30 | 54 | 93.3% | 5 | 6 | 83.3% |
| Identity.Application.Features.Commands.CreateUser.CreateUserCommand | 7 | 3 | 10 | 94 | 70% | 0 | 0 |  |
| Identity.Application.Features.Commands.CreateUser.CreateUserCommandHandler | 53 | 3 | 56 | 94 | 94.6% | 11 | 16 | 68.7% |
| Identity.Application.Features.Commands.DeleteUserAccount.DeleteUserAccountCommand | 5 | 0 | 5 | 84 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.DeleteUserAccount.DeleteUserAccountCommandHandler | 28 | 10 | 38 | 84 | 73.6% | 10 | 18 | 55.5% |
| Identity.Application.Features.Commands.ProcessGoogleSsoLogin.ProcessGoogleSsoLoginCommand | 10 | 0 | 10 | 291 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.ProcessGoogleSsoLogin.ProcessGoogleSsoLoginCommandHandler | 152 | 48 | 200 | 291 | 76% | 20 | 42 | 47.6% |
| Identity.Application.Features.Commands.ProcessLegacyEmailLogin.ProcessLegacyEmailLoginCommand | 11 | 0 | 11 | 426 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.ProcessLegacyEmailLogin.ProcessLegacyEmailLoginCommandHandler | 229 | 72 | 301 | 426 | 76% | 43 | 76 | 56.5% |
| Identity.Application.Features.Commands.ProcessLegacyTwoFactor.ProcessLegacyTwoFactorCommand | 12 | 0 | 12 | 229 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.ProcessLegacyTwoFactor.ProcessLegacyTwoFactorCommandHandler | 129 | 27 | 156 | 229 | 82.6% | 23 | 36 | 63.8% |
| Identity.Application.Features.Commands.ProcessLogoutSession.ProcessLogoutSessionCommand | 7 | 0 | 7 | 126 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.ProcessLogoutSession.ProcessLogoutSessionCommandHandler | 55 | 21 | 76 | 126 | 72.3% | 23 | 36 | 63.8% |
| Identity.Application.Features.Commands.ProcessRefreshToken.ProcessRefreshTokenCommand | 5 | 0 | 5 | 162 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.ProcessRefreshToken.ProcessRefreshTokenCommandHandler | 62 | 43 | 105 | 162 | 59% | 17 | 36 | 47.2% |
| Identity.Application.Features.Commands.RegisterUser.RegisterUserCommand | 13 | 1 | 14 | 193 | 92.8% | 0 | 0 |  |
| Identity.Application.Features.Commands.RegisterUser.RegisterUserCommandHandler | 117 | 4 | 121 | 193 | 96.6% | 29 | 36 | 80.5% |
| Identity.Application.Features.Commands.RequestPasswordRecovery.RequestPasswordRecoveryCommand | 4 | 0 | 4 | 122 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.RequestPasswordRecovery.RequestPasswordRecoveryCommandHandler | 47 | 33 | 80 | 122 | 58.7% | 8 | 18 | 44.4% |
| Identity.Application.Features.Commands.ResetPassword.ResetPasswordCommand | 6 | 0 | 6 | 171 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.ResetPassword.ResetPasswordCommandHandler | 49 | 54 | 103 | 171 | 47.5% | 15 | 46 | 32.6% |
| Identity.Application.Features.Commands.RevokeUserRole.RevokeUserRoleCommand | 4 | 0 | 4 | 9 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.RevokeUserRole.RevokeUserRoleCommandHandler | 34 | 10 | 44 | 76 | 77.2% | 10 | 14 | 71.4% |
| Identity.Application.Features.Commands.Staff.CreateStaff.CreateStaffCommand | 9 | 1 | 10 | 160 | 90% | 0 | 0 |  |
| Identity.Application.Features.Commands.Staff.CreateStaff.CreateStaffCommandHandler | 83 | 17 | 100 | 160 | 83% | 19 | 40 | 47.5% |
| Identity.Application.Features.Commands.Staff.DeleteStaff.DeleteStaffCommand | 5 | 0 | 5 | 83 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.Staff.DeleteStaff.DeleteStaffCommandHandler | 29 | 9 | 38 | 83 | 76.3% | 14 | 24 | 58.3% |
| Identity.Application.Features.Commands.Staff.UpdateStaff.UpdateStaffCommand | 7 | 1 | 8 | 113 | 87.5% | 0 | 0 |  |
| Identity.Application.Features.Commands.Staff.UpdateStaff.UpdateStaffCommandHandler | 41 | 22 | 63 | 113 | 65% | 20 | 34 | 58.8% |
| Identity.Application.Features.Commands.Staff.UpdateStaffStatus.UpdateStaffStatusCommand | 6 | 0 | 6 | 116 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.Staff.UpdateStaffStatus.UpdateStaffStatusCommandHandler | 43 | 20 | 63 | 116 | 68.2% | 25 | 44 | 56.8% |
| Identity.Application.Features.Commands.UpdateUserAccountStatus.UpdateUserAccountStatusCommand | 6 | 0 | 6 | 87 | 100% | 0 | 0 |  |
| Identity.Application.Features.Commands.UpdateUserAccountStatus.UpdateUserAccountStatusCommandHandler | 27 | 13 | 40 | 87 | 67.5% | 10 | 20 | 50% |
| Identity.Application.Features.Queries.GetActiveSessionsAndDevices.GetActiveSessionsAndDevicesQuery | 9 | 0 | 9 | 117 | 100% | 0 | 0 |  |
| Identity.Application.Features.Queries.GetActiveSessionsAndDevices.GetActiveSessionsAndDevicesQueryHandler | 77 | 2 | 79 | 117 | 97.4% | 20 | 22 | 90.9% |
| Identity.Application.Features.Queries.GetUserById.GetUserByIdQuery | 1 | 0 | 1 | 32 | 100% | 0 | 0 |  |
| Identity.Application.Features.Queries.GetUserById.GetUserByIdQueryHandler | 12 | 0 | 12 | 32 | 100% | 4 | 4 | 100% |
| Identity.Application.Features.Queries.GetUserRoles.GetUserRolesQuery | 1 | 0 | 1 | 46 | 100% | 0 | 0 |  |
| Identity.Application.Features.Queries.GetUserRoles.GetUserRolesQueryHandler | 19 | 4 | 23 | 46 | 82.6% | 2 | 4 | 50% |
| Identity.Application.Features.Queries.GetUsersList.GetUsersListQuery | 9 | 0 | 9 | 45 | 100% | 0 | 0 |  |
| Identity.Application.Features.Queries.GetUsersList.GetUsersListQueryHandler | 19 | 0 | 19 | 45 | 100% | 3 | 6 | 50% |
| Identity.Application.Features.Queries.Staff.GetStaffById.GetStaffByIdQuery | 1 | 0 | 1 | 31 | 100% | 0 | 0 |  |
| Identity.Application.Features.Queries.Staff.GetStaffById.GetStaffByIdQueryHandler | 11 | 1 | 12 | 31 | 91.6% | 3 | 4 | 75% |
| Identity.Application.Features.Queries.Staff.GetStaffList.GetStaffListQuery | 9 | 0 | 9 | 45 | 100% | 0 | 0 |  |
| Identity.Application.Features.Queries.Staff.GetStaffList.GetStaffListQueryHandler | 19 | 0 | 19 | 45 | 100% | 3 | 6 | 50% |
| Identity.Application.Interfaces.GoogleUserInfo | 4 | 1 | 5 | 46 | 80% | 0 | 0 |  |
| Identity.Application.Validators.GetActiveSessionsAndDevicesValidator | 9 | 0 | 9 | 19 | 100% | 0 | 0 |  |
| Identity.Application.Validators.ProcessGoogleSsoLoginValidator | 5 | 0 | 5 | 13 | 100% | 0 | 0 |  |
| Identity.Application.Validators.ProcessLegacyEmailLoginValidator | 10 | 0 | 10 | 19 | 100% | 0 | 0 |  |
| Identity.Application.Validators.ProcessLegacyTwoFactorValidator | 8 | 0 | 8 | 17 | 100% | 0 | 0 |  |
| Identity.Application.Validators.ProcessLogoutSessionValidator | 8 | 0 | 8 | 17 | 100% | 6 | 6 | 100% |
| Identity.Application.Validators.RegisterUserValidator | 31 | 0 | 31 | 55 | 100% | 11 | 12 | 91.6% |
| Identity.Application.Validators.RequestPasswordRecoveryValidator | 6 | 0 | 6 | 14 | 100% | 0 | 0 |  |
| Identity.Application.Validators.ResetPasswordValidator | 17 | 0 | 17 | 28 | 100% | 0 | 0 |  |
| **Identity.Domain** | **243** | **57** | **300** | **1050** | **81%** | **40** | **64** | **62.5%** |
| Identity.Domain.Constants.AccountStatusConstants | 2 | 4 | 6 | 127 | 33.3% | 0 | 2 | 0% |
| Identity.Domain.Constants.RoleConstants | 35 | 0 | 35 | 127 | 100% | 15 | 20 | 75% |
| Identity.Domain.Entities.AccountDevice | 13 | 9 | 22 | 33 | 59% | 0 | 8 | 0% |
| Identity.Domain.Entities.AccountSession | 17 | 3 | 20 | 31 | 85% | 1 | 2 | 50% |
| Identity.Domain.Entities.AccountStatusHistory | 7 | 7 | 14 | 27 | 50% | 0 | 0 |  |
| Identity.Domain.Entities.AuthToken | 17 | 3 | 20 | 33 | 85% | 2 | 4 | 50% |
| Identity.Domain.Entities.ExternalLogin | 7 | 3 | 10 | 18 | 70% | 0 | 0 |  |
| Identity.Domain.Entities.LoginAttempt | 10 | 3 | 13 | 21 | 76.9% | 0 | 0 |  |
| Identity.Domain.Entities.Role | 8 | 1 | 9 | 18 | 88.8% | 0 | 0 |  |
| Identity.Domain.Entities.Staff | 35 | 9 | 44 | 59 | 79.5% | 2 | 6 | 33.3% |
| Identity.Domain.Entities.User | 68 | 5 | 73 | 107 | 93.1% | 20 | 22 | 90.9% |
| Identity.Domain.Entities.UserRole | 0 | 8 | 8 | 16 | 0% | 0 | 0 |  |
| Identity.Domain.Events.IdentityCreatedEvent | 0 | 1 | 1 | 3 | 0% | 0 | 0 |  |
| Identity.Domain.Exceptions.AccountLockedException | 5 | 0 | 5 | 61 | 100% | 0 | 0 |  |
| Identity.Domain.Exceptions.ConflictException | 1 | 0 | 1 | 61 | 100% | 0 | 0 |  |
| Identity.Domain.Exceptions.ForbiddenException | 1 | 0 | 1 | 61 | 100% | 0 | 0 |  |
| Identity.Domain.Exceptions.IdentityException | 2 | 0 | 2 | 61 | 100% | 0 | 0 |  |
| Identity.Domain.Exceptions.IdentityValidationException | 12 | 0 | 12 | 61 | 100% | 0 | 0 |  |
| Identity.Domain.Exceptions.NotFoundException | 2 | 0 | 2 | 61 | 100% | 0 | 0 |  |
| Identity.Domain.Exceptions.UnauthorizedException | 1 | 0 | 1 | 61 | 100% | 0 | 0 |  |
| Identity.Domain.ValueObjects.IdentityValueObject | 0 | 1 | 1 | 3 | 0% | 0 | 0 |  |
| **Identity.Infrastructure** | **970** | **734** | **1704** | **8915** | **56.9%** | **133** | **390** | **34.1%** |
| Identity.Infrastructure.DependencyInjection | 0 | 30 | 30 | 52 | 0% | 0 | 12 | 0% |
| Identity.Infrastructure.Messaging.IntegrationEventHandler | 0 | 2 | 2 | 11 | 0% | 0 | 6 | 0% |
| Identity.Infrastructure.Persistence.Context.IdentityDbContext | 298 | 3 | 301 | 325 | 99% | 0 | 0 |  |
| Identity.Infrastructure.Persistence.IdentityDataSeeder | 0 | 149 | 149 | 160 | 0% | 0 | 24 | 0% |
| Identity.Infrastructure.Persistence.Repositories.AuthTokenRepository | 19 | 5 | 24 | 1099 | 79.1% | 0 | 0 |  |
| Identity.Infrastructure.Persistence.Repositories.ExternalLoginRepository | 18 | 0 | 18 | 1099 | 100% | 0 | 0 |  |
| Identity.Infrastructure.Persistence.Repositories.LoginAttemptRepository | 0 | 10 | 10 | 1099 | 0% | 0 | 0 |  |
| Identity.Infrastructure.Persistence.Repositories.StaffRepository | 185 | 63 | 248 | 1099 | 74.5% | 37 | 90 | 41.1% |
| Identity.Infrastructure.Persistence.Repositories.UserDeviceRepository | 0 | 27 | 27 | 1099 | 0% | 0 | 0 |  |
| Identity.Infrastructure.Persistence.Repositories.UserRepository | 265 | 119 | 384 | 1099 | 69% | 51 | 116 | 43.9% |
| Identity.Infrastructure.Persistence.Repositories.UserSessionRepository | 20 | 28 | 48 | 1099 | 41.6% | 0 | 2 | 0% |
| Identity.Infrastructure.Security.GoogleTokenValidator | 0 | 77 | 77 | 119 | 0% | 0 | 48 | 0% |
| Identity.Infrastructure.Security.JwtTokenGenerator | 62 | 39 | 101 | 141 | 61.3% | 18 | 30 | 60% |
| Identity.Infrastructure.Security.LoggingEmailService | 0 | 18 | 18 | 34 | 0% | 0 | 0 |  |
| Identity.Infrastructure.Security.Pbkdf2PasswordHasher | 19 | 5 | 24 | 49 | 79.1% | 5 | 8 | 62.5% |
| Identity.Infrastructure.Security.SmtpEmailService | 0 | 148 | 148 | 191 | 0% | 0 | 28 | 0% |
| Identity.Infrastructure.Security.TotpTwoFactorService | 84 | 11 | 95 | 140 | 88.4% | 22 | 26 | 84.6% |

