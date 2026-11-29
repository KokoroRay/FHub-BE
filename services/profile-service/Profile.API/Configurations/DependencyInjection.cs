using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Profile.Infrastructure.Persistence.Context;
using Profile.Infrastructure.Persistence.Repositories;
using Profile.Application.Interfaces;

namespace Profile.API.Configurations;

// Lớp mở rộng đăng ký DI cho tầng API (Infrastructure và Application)
public static class DependencyInjection
{
    // Đăng ký DbContext PostgreSQL và các Repository vào DI container
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Lấy chuỗi kết nối từ cấu hình hoặc ghép từ các biến môi trường PostgreSQL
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

        // Cấu hình EF Core sử dụng PostgreSQL với bảng lịch sử migration riêng trong schema Profile
        services.AddDbContext<ProfileDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Profile")));

        // Đăng ký các Repository theo vòng đời Scoped (mỗi HTTP request 1 instance)
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IMutedTagRepository, MutedTagRepository>();
        services.AddScoped<IProfileLinkRepository, ProfileLinkRepository>();
        services.AddScoped<IDataExportRequestRepository, DataExportRequestRepository>();

        return services;
    }

    // Đăng ký các dịch vụ tầng Application (MediatR, AutoMapper, FluentValidation)
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Ủy quyền cho tầng Application tự đăng ký các dịch vụ của mình
        Profile.Application.DependencyInjection.AddApplicationServices(services);
        return services;
    }
}
