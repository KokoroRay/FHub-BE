using FHub.Messaging;
using Governance.Application.Interfaces;
using Governance.Infrastructure.Persistence.Context;
using Governance.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Governance.Infrastructure;

// Lớp mở rộng đăng ký toàn bộ dịch vụ tầng Infrastructure (DbContext, Repository, Integration Events)
public static class DependencyInjection
{
    // Đăng ký kết nối PostgreSQL, các repository và hệ thống xử lý integration event
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Lấy chuỗi kết nối từ cấu hình hoặc tự lắp ghép từ biến môi trường nếu chưa thiết lập DefaultConnection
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

        // Cấu hình GovernanceDbContext dùng PostgreSQL với bảng lịch sử migration thuộc schema Governance
        services.AddDbContext<GovernanceDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Governance")));

        // Đăng ký các repository theo vòng đời Scoped
        services.AddScoped<IGovernanceAccountRepository, GovernanceAccountRepository>();
        services.AddScoped<IVerificationRequestRepository, VerificationRequestRepository>();
        services.AddScoped<IContentReportRepository, ContentReportRepository>();
        services.AddScoped<IGovernanceActionRepository, GovernanceActionRepository>();
        services.AddScoped<ISupportTicketRepository, SupportTicketRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<ICommunityModerationRepository, CommunityModerationRepository>();

        // Đăng ký consumer nhận sự kiện tích hợp từ identity-service, profile-service và content-service
        services.AddIntegrationEvents<GovernanceDbContext, Governance.Infrastructure.Messaging.IntegrationEventHandler>(configuration, "governance-service", "Governance", "identity-service", "profile-service", "content-service");
        return services;
    }
}
