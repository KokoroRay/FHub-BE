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

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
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

        services.AddDbContext<IdentityDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Identity")));

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IStaffRepository, StaffRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IUserDeviceRepository, UserDeviceRepository>();
        services.AddScoped<IAuthTokenRepository, AuthTokenRepository>();
        services.AddScoped<IExternalLoginRepository, ExternalLoginRepository>();
        services.AddScoped<ILoginAttemptRepository, LoginAttemptRepository>();

        // Security & External Services
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<ITwoFactorService, TotpTwoFactorService>();
        services.AddSingleton<IRegistrationOtpService, InMemoryRegistrationOtpService>();
        services.AddHttpClient<IGoogleTokenValidator, GoogleTokenValidator>();
        services.AddScoped<IEmailService, SmtpEmailService>();
        services.AddScoped<IdentityDataSeeder>();

        services.AddIntegrationEvents<IdentityDbContext, Identity.Infrastructure.Messaging.IntegrationEventHandler>(configuration, "identity-service", "Identity", "profile-service");
        return services;
    }
}
