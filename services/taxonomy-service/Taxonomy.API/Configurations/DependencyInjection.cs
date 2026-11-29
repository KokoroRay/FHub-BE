using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxonomy.Application;
using Taxonomy.Infrastructure;

namespace Taxonomy.API.Configurations;

// Lớp mở rộng đăng ký các dịch vụ tầng API vào DI container
public static class ApiDependencyInjection
{
    // Đăng ký đồng thời các dịch vụ tầng Application và Infrastructure
    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddApplicationServices();
        services.AddInfrastructureServices(configuration);
        return services;
    }
}
