using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Profile.Application.Behaviors;
using Profile.Application.Mappings;

namespace Profile.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // AutoMapper — đăng ký tất cả profiles trong assembly này
        services.AddAutoMapper(cfg => cfg.AddMaps(typeof(MappingProfile).Assembly));

        // MediatR — đăng ký tất cả Handlers trong assembly này
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        // FluentValidation — đăng ký tất cả Validators trong assembly này
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        // Pipeline Behavior: chạy Validation trước mọi Command/Query
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
