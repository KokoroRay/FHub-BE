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

        services.AddDbContext<TaxonomyDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Taxonomy")));

        services.AddScoped<ICampusRepository, CampusRepository>();
        services.AddScoped<IMajorRepository, MajorRepository>();
        services.AddScoped<Taxonomy.Application.Interfaces.ICourseNodeRepository, CourseNodeRepository>();

        return services;
    }
}
