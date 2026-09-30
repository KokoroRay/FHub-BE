using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Content.Infrastructure.Persistence.Context;
using Content.Application.Behaviors;
using Content.Application.Interfaces;
using Content.Application.Validators.Articles;
using Content.Infrastructure.Persistence.Repositories;
using Content.Infrastructure.Security;
using FluentValidation;
using Npgsql;

namespace Content.API.Configurations;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // DB_V3 uses timestamp without time zone. Keep trigger and application clocks in UTC.
        var connectionString = new NpgsqlConnectionStringBuilder(configuration.GetConnectionString("DefaultConnection"))
        { Timezone = "UTC" }.ConnectionString;

        services.AddDbContext<ContentDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Content")));

        services.AddScoped<IArticleRepository, ArticleRepository>();
        services.AddSingleton<IRichTextSanitizer, RichTextSanitizer>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(ArticleRequestValidator).Assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        services.AddValidatorsFromAssemblyContaining<ArticleRequestValidator>();
        return services;
    }
}
