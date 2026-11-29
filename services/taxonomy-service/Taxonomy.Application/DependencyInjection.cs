using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using Taxonomy.Application.Behaviors;

namespace Taxonomy.Application;

// Đăng ký các dịch vụ tầng Application (MediatR, FluentValidation, AutoMapper) vào DI container
public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Đăng ký MediatR và pipeline behavior kiểm tra dữ liệu đầu vào
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        // Tự động đăng ký toàn bộ validator từ assembly hiện tại
        services.AddValidatorsFromAssembly(assembly);

        // Đăng ký cấu hình ánh xạ AutoMapper
        services.AddAutoMapper(cfg => cfg.AddMaps(assembly));

        return services;
    }
}
