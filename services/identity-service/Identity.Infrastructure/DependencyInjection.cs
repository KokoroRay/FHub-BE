using FHub.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Identity.Application.Interfaces;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Persistence.Context;
using Identity.Infrastructure.Persistence.Repositories;
using Identity.Infrastructure.Security;

namespace Identity.Infrastructure;

// Lớp mở rộng đăng ký các dịch vụ tầng Infrastructure vào DI container
public static class DependencyInjection
{
    // Đăng ký DbContext PostgreSQL, các Repository, dịch vụ bảo mật và Integration Events
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Lấy chuỗi kết nối từ cấu hình, nếu không có thì ghép từ các biến môi trường DB_* / POSTGRES_*
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var host = configuration["DB_HOST"] ?? "localhost";
            var port = configuration["DB_PORT"] ?? "5432";
            var db = configuration["POSTGRES_DB"] ?? "postgres";
            var user = configuration["POSTGRES_USER"] ?? "postgres";
            var pass = configuration["POSTGRES_PASSWORD"] ?? "123456";
            connectionString = $"Host={host};Port={port};Database={db};Username={user};Password={pass};SearchPath=Identity";
        }

        // Cấu hình IdentityDbContext dùng PostgreSQL với bảng lịch sử migration riêng trong schema Identity
        services.AddDbContext<IdentityDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Identity")));

        // Đăng ký các Repository truy xuất dữ liệu
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IStaffRepository, StaffRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IUserDeviceRepository, UserDeviceRepository>();
        services.AddScoped<IAuthTokenRepository, AuthTokenRepository>();
        services.AddScoped<IExternalLoginRepository, ExternalLoginRepository>();
        services.AddScoped<ILoginAttemptRepository, LoginAttemptRepository>();

        // Đăng ký các dịch vụ bảo mật, xác thực và gửi email
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<ITwoFactorService, TotpTwoFactorService>();
        services.AddSingleton<IRegistrationOtpService, InMemoryRegistrationOtpService>();
        services.AddHttpClient<IGoogleTokenValidator, GoogleTokenValidator>();
        services.AddScoped<IEmailService, SmtpEmailService>();
        services.AddScoped<IdentityDataSeeder>();

        // Đăng ký Outbox/Inbox Integration Events để đồng bộ dữ liệu với profile-service
        services.AddIntegrationEvents<IdentityDbContext, Identity.Infrastructure.Messaging.IntegrationEventHandler>(configuration, "identity-service", "Identity", "profile-service");
        return services;
    }
}
