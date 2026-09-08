using System.Reflection;
using Academic.Taxonomy.Application.Behaviors;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Application.Mappings;
using Academic.Taxonomy.Infrastructure.Persistence.Context;
using Academic.Taxonomy.Infrastructure.Persistence.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Academic.Taxonomy.API.Configurations;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        
        services.AddDbContext<AcademicTaxonomyDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "academic_service"))
                   .UseLowerCaseNamingConvention());

        services.AddScoped<ICampusRepository, CampusRepository>();
        services.AddScoped<ICourseNodeRepository, CourseNodeRepository>();
        services.AddScoped<IMajorRepository, MajorRepository>();

        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var applicationAssembly = typeof(CampusProfile).Assembly;

        services.AddAutoMapper(cfg => cfg.AddMaps(applicationAssembly));
        services.AddValidatorsFromAssembly(applicationAssembly);
        
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(applicationAssembly);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        });

        return services;
    }
}
