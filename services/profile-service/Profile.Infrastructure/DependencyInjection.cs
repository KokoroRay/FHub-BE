using FHub.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Profile.Application.Interfaces;
using Profile.Infrastructure.Persistence.Context;
using Profile.Infrastructure.Persistence.Repositories;

namespace Profile.Infrastructure;

// ╔══════════════════════════════════════════════════════════════════════════════╗
// ║  PROFILE SERVICE — INFRASTRUCTURE DEPENDENCY INJECTION (DI)                 ║
// ║  Tầng: Infrastructure Layer                                                 ║
// ║  Mục đích: Cấu hình và đăng ký các dịch vụ thuộc về kỹ thuật, kết nối DB,   ║
// ║            cài đặt cụ thể của các Repositories.                             ║
// ║                                                                              ║
// ║  Tại sao cần file này?                                                      ║
// ║  - Để giữ tầng API (Program.cs) sạch sẽ. API chỉ cần gọi                    ║
// ║    services.AddInfrastructureServices() là mọi thứ liên quan đến DB,        ║
// ║    Repositories sẽ được tự động tiêm (inject) vào.                          ║
// ╚══════════════════════════════════════════════════════════════════════════════╝
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1. Lấy chuỗi kết nối (Connection String) từ appsettings.json hoặc env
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

        // 2. Đăng ký ProfileDbContext (EF Core)
        // - Sử dụng PostgreSQL (UseNpgsql).
        // - Đổi tên bảng lịch sử Migration thành "__EFMigrationsHistory" và đặt trong schema "Profile"
        //   để không bị đụng hàng với các service khác chung DB.
        services.AddDbContext<ProfileDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Profile")));

        // 3. Đăng ký các Repositories
        // - AddScoped: Mỗi request HTTP (API call) sẽ tạo ra 1 instance mới của Repository.
        // - Khi tầng Application (Handlers) yêu cầu interface (ví dụ IUserProfileRepository),
        //   hệ thống sẽ tự động cung cấp implementation (UserProfileRepository).
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IMutedTagRepository, MutedTagRepository>();
        services.AddScoped<IProfileLinkRepository, ProfileLinkRepository>();
        services.AddScoped<IDataExportRequestRepository, DataExportRequestRepository>();

        services.AddIntegrationEvents<ProfileDbContext, Profile.Infrastructure.Messaging.IntegrationEventHandler>(configuration, "profile-service", "Profile", "identity-service", "taxonomy-service");
        return services;
    }
}
