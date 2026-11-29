using FHub.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Profile.Application.Interfaces;
using Profile.Infrastructure.Persistence.Context;
using Profile.Infrastructure.Persistence.Repositories;

namespace Profile.Infrastructure;

// Lớp mở rộng đăng ký các dịch vụ tầng Infrastructure (DbContext, Repository, Integration Events)
public static class DependencyInjection
{
    // Đăng ký kết nối PostgreSQL, các Repository và hệ thống Integration Events vào DI container
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Lấy chuỗi kết nối từ appsettings.json hoặc ghép từ các biến môi trường PostgreSQL
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var host = configuration["DB_HOST"] ?? "localhost";
            var port = configuration["DB_PORT"] ?? "5432";
            var db = configuration["POSTGRES_DB"] ?? "postgres";
            var user = configuration["POSTGRES_USER"] ?? "postgres";
            var pass = configuration["POSTGRES_PASSWORD"] ?? "123456";
            connectionString = $"Host={host};Port={port};Database={db};Username={user};Password={pass};SearchPath=Profile";
        }

        // Đăng ký ProfileDbContext dùng PostgreSQL với bảng lịch sử migration riêng trong schema Profile
        services.AddDbContext<ProfileDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Profile")));

        // Đăng ký các Repository theo vòng đời Scoped (mỗi HTTP request 1 instance)
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IMutedTagRepository, MutedTagRepository>();
        services.AddScoped<IProfileLinkRepository, ProfileLinkRepository>();
        services.AddScoped<IDataExportRequestRepository, DataExportRequestRepository>();

        // Đăng ký hệ thống lắng nghe và phát sự kiện tích hợp (đăng ký nhận sự kiện từ identity-service và taxonomy-service)
        services.AddIntegrationEvents<ProfileDbContext, Profile.Infrastructure.Messaging.IntegrationEventHandler>(configuration, "profile-service", "Profile", "identity-service", "taxonomy-service");
        return services;
    }
}
