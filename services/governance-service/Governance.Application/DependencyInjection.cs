using FluentValidation;
using Governance.Application.Behaviors;
using Governance.Application.Features.Commands.GovernanceAccounts;
using Governance.Application.Mappings;
using Governance.Application.Validators.GovernanceAccounts;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Governance.Application;

// Phương thức mở rộng đăng ký các dịch vụ tầng Application vào DI container.
public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // MediatR — tự động quét và đăng ký các handler cùng pipeline kiểm tra hợp lệ
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(WipeUserAccountCommand).Assembly);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        });

        // FluentValidation — tự động đăng ký toàn bộ validator trong assembly
        services.AddValidatorsFromAssembly(
            typeof(WipeUserAccountValidator).Assembly,
            includeInternalTypes: true);

        // AutoMapper — đăng ký các profile ánh xạ trong assembly
        services.AddAutoMapper(cfg => cfg.AddMaps(typeof(GovernanceMappingProfile).Assembly));

        return services;
    }
}
