using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Profile.Infrastructure.Persistence.Context;
using Profile.Infrastructure.Persistence.Repositories;
using Profile.Application.Interfaces;

namespace Profile.API.Configurations;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.AddDbContext<ProfileDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Profile")));

        // Repositories
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IMutedTagRepository, MutedTagRepository>();
        services.AddScoped<IProfileLinkRepository, ProfileLinkRepository>();
        services.AddScoped<IDataExportRequestRepository, DataExportRequestRepository>();

        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Gọi Application DI để register MediatR, AutoMapper, FluentValidation
        Profile.Application.DependencyInjection.AddApplicationServices(services);
        return services;
    }
}
