using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

namespace Governance.API.Configurations;

/// <summary>
/// Kept for backwards-compatibility; actual registration is now handled by
/// Governance.Application.DependencyInjection and Governance.Infrastructure.DependencyInjection.
/// </summary>
public static class DependencyInjection
{
    [Obsolete("Use builder.Services.AddApplicationServices() and builder.Services.AddInfrastructureServices() instead.")]
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        => services;

    [Obsolete("Use builder.Services.AddApplicationServices() instead.")]
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        => services;
}
