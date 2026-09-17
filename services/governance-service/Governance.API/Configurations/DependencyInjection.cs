using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using MediatR;
using Governance.Application.Behaviors;
using Governance.Application.Interfaces;
using Governance.Application.Interfaces.Clients;
using Governance.Application.Interfaces.Messaging;
using Governance.Infrastructure.Clients;
using Governance.Infrastructure.Messaging;
using Governance.Infrastructure.Persistence.Context;

namespace Governance.API.Configurations;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        
        services.AddDbContext<GovernanceDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "governance_service")));

        services.AddScoped<IGovernanceDbContext>(provider => provider.GetRequiredService<GovernanceDbContext>());

        // Register HTTP Typed Clients for Microservices
        var identityServiceUrl = configuration["ServiceUrls:IdentityService"] ?? "http://localhost:5001";
        services.AddHttpClient<IIdentityServiceClient, IdentityServiceClient>(client =>
        {
            client.BaseAddress = new Uri(identityServiceUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        var profileServiceUrl = configuration["ServiceUrls:ProfileService"] ?? "http://localhost:5002";
        services.AddHttpClient<IProfileServiceClient, ProfileServiceClient>(client =>
        {
            client.BaseAddress = new Uri(profileServiceUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        // Register Messaging Producer
        services.AddSingleton<IKafkaEventProducer, KafkaEventProducer>();

        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Register MediatR from Governance.Application
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(Governance.Application.DTOs.PagedResult<>).Assembly);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        });

        // Register FluentValidation Validators
        services.AddValidatorsFromAssembly(typeof(Governance.Application.Validators.ApplySanctionValidator).Assembly);

        return services;
    }
}
