using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

namespace Academic.Taxonomy.API.Configurations;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Register Infrastructure services here
        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Register Application services here
        return services;
    }
}
