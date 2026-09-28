using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxonomy.Application.Behaviors;
using Taxonomy.Application.Interfaces;
using Taxonomy.Application.Mappings;
using Taxonomy.Infrastructure.Persistence.Context;
using Taxonomy.Infrastructure.Persistence.Repositories;

namespace Taxonomy.API.Configurations;

/// <summary>
/// Extension methods for registering services by architectural layer.
/// Keeps <c>Program.cs</c> clean and layer boundaries explicit.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers all Infrastructure services: EF Core DbContext and repositories.
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is missing from configuration.");

        services.AddDbContext<TaxonomyDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Taxonomy")));

        // Repository registrations
        services.AddScoped<ICourseNodeRepository, CourseNodeRepository>();

        return services;
    }

    /// <summary>
    /// Registers all Application services: MediatR, FluentValidation, AutoMapper.
    /// </summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // MediatR — scans all handlers in the Application assembly
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(
                typeof(Taxonomy.Application.Features.Commands.CourseNodes.CreateCourseNodeCommand).Assembly);

            // Register the validation pipeline behavior
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        });

        // FluentValidation — scans all validators in the Application assembly
        services.AddValidatorsFromAssembly(
            typeof(Taxonomy.Application.Validators.CourseNodes.CreateCourseNodeValidator).Assembly,
            includeInternalTypes: true);

        // AutoMapper — scans all profiles in the Application assembly
        services.AddAutoMapper(cfg => cfg.AddMaps(typeof(CourseNodeMappingProfile).Assembly));

        return services;
    }
}
