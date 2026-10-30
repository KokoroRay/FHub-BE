using FHub.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxonomy.Domain.Interfaces;
using Taxonomy.Infrastructure.Persistence.Context;
using Taxonomy.Infrastructure.Persistence.Repositories;

namespace Taxonomy.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var host = configuration["DB_HOST"] ?? "localhost";
            var port = configuration["DB_PORT"] ?? "5432";
            var db = configuration["POSTGRES_DB"] ?? "postgres";
            var user = configuration["POSTGRES_USER"] ?? "postgres";
            var pass = configuration["POSTGRES_PASSWORD"] ?? "123456";
            connectionString = $"Host={host};Port={port};Database={db};Username={user};Password={pass};SearchPath=Taxonomy";
        }

        services.AddDbContext<TaxonomyDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Taxonomy")));

        services.AddScoped<ICampusRepository, CampusRepository>();
        services.AddScoped<IMajorRepository, MajorRepository>();
        services.AddScoped<ISpecializationRepository, SpecializationRepository>();
        services.AddScoped<Taxonomy.Application.Interfaces.ICourseNodeRepository, CourseNodeRepository>();
        services.AddScoped<Taxonomy.Application.Interfaces.ISemanticTagRepository, SemanticTagRepository>();

        services.AddIntegrationEvents<TaxonomyDbContext, Taxonomy.Infrastructure.Messaging.IntegrationEventHandler>(configuration, "taxonomy-service", "Taxonomy", "content-service");
        return services;
    }
}
