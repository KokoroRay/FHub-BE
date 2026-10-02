using FluentValidation;
using Governance.Application.Behaviors;
using Governance.Application.Features.Commands.GovernanceAccounts;
using Governance.Application.Mappings;
using Governance.Application.Validators.GovernanceAccounts;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Governance.Application;

/// <summary>
/// Extension method to register all Application layer services.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // MediatR — auto-discovers all handlers in this assembly
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(WipeUserAccountCommand).Assembly);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        });

        // FluentValidation — auto-discovers all validators in this assembly
        services.AddValidatorsFromAssembly(
            typeof(WipeUserAccountValidator).Assembly,
            includeInternalTypes: true);

        // AutoMapper — register all profiles in this assembly
        services.AddAutoMapper(cfg => cfg.AddMaps(typeof(GovernanceMappingProfile).Assembly));

        return services;
    }
}
