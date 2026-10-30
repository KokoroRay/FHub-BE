using FHub.Messaging;
using Governance.Application.Interfaces;
using Governance.Infrastructure.Persistence.Context;
using Governance.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Governance.Infrastructure;

/// <summary>
/// Extension method to register all Infrastructure layer services.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var host = configuration["DB_HOST"] ?? "localhost";
            var port = configuration["DB_PORT"] ?? "5432";
            var db = configuration["POSTGRES_DB"] ?? "postgres";
            var user = configuration["POSTGRES_USER"] ?? "postgres";
            var pass = configuration["POSTGRES_PASSWORD"] ?? "123456";
            connectionString = $"Host={host};Port={port};Database={db};Username={user};Password={pass};SearchPath=Governance";
        }

        services.AddDbContext<GovernanceDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Governance")));

        // Repository registrations
        services.AddScoped<IGovernanceAccountRepository, GovernanceAccountRepository>();
        services.AddScoped<IVerificationRequestRepository, VerificationRequestRepository>();
        services.AddScoped<IContentReportRepository, ContentReportRepository>();
        services.AddScoped<IGovernanceActionRepository, GovernanceActionRepository>();
        services.AddScoped<ISupportTicketRepository, SupportTicketRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<ICommunityModerationRepository, CommunityModerationRepository>();

        services.AddIntegrationEvents<GovernanceDbContext, Governance.Infrastructure.Messaging.IntegrationEventHandler>(configuration, "governance-service", "Governance", "identity-service", "profile-service", "content-service");
        return services;
    }
}
