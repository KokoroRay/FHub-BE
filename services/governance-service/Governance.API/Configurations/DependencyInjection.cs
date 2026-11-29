using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

namespace Governance.API.Configurations;

// Giữ lại để tương thích ngược; việc đăng ký DI thực tế đã chuyển sang tầng Application và Infrastructure
public static class DependencyInjection
{
    // Phương thức cũ đăng ký dịch vụ Infrastructure (không còn sử dụng)
    [Obsolete("Use builder.Services.AddApplicationServices() and builder.Services.AddInfrastructureServices() instead.")]
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        => services;

    // Phương thức cũ đăng ký dịch vụ Application (không còn sử dụng)
    [Obsolete("Use builder.Services.AddApplicationServices() instead.")]
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        => services;
}
