using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Identity.Application.Behaviors;

namespace Identity.Application;

// Đăng ký các dịch vụ tầng Application (MediatR, FluentValidation, AutoMapper) vào DI container.
public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Đăng ký MediatR và pipeline kiểm tra dữ liệu đầu vào
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        });

        // Đăng ký tất cả validator FluentValidation trong assembly
        services.AddValidatorsFromAssembly(
            typeof(DependencyInjection).Assembly,
            includeInternalTypes: true);

        // Đăng ký cấu hình mapping của AutoMapper
        services.AddAutoMapper(cfg => cfg.AddMaps(typeof(DependencyInjection).Assembly));

        return services;
    }
}
