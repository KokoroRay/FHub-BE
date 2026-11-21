using FHub.Messaging;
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
        var rawConn = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(rawConn))
        {
            var host = configuration["DB_HOST"] ?? "localhost";
            var port = configuration["DB_PORT"] ?? "5432";
            var db = configuration["POSTGRES_DB"] ?? "postgres";
            var user = configuration["POSTGRES_USER"] ?? "postgres";
            var pass = configuration["POSTGRES_PASSWORD"] ?? "123456";
            rawConn = $"Host={host};Port={port};Database={db};Username={user};Password={pass};SearchPath=Content";
        }

        var connectionString = new NpgsqlConnectionStringBuilder(rawConn)
        { Timezone = "UTC" }.ConnectionString;

        services.AddDbContext<ContentDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Content")));

        services.AddScoped<IArticleRepository, ArticleRepository>();
        services.AddScoped<IStudyMaterialRepository, StudyMaterialRepository>();
        services.AddScoped<IWorkflowRepository, WorkflowRepository>();
        services.AddScoped<ISeriesRepository, SeriesRepository>();
        services.AddScoped<ICourseReviewRepository, CourseReviewRepository>();
        services.AddScoped<IQuestionRepository, QuestionRepository>();
        services.AddScoped<IAnswerRepository, AnswerRepository>();
        var r2AccountId = configuration["R2_ACCOUNT_ID"] ?? configuration["R2:AccountId"];
        if (!string.IsNullOrWhiteSpace(r2AccountId))
        {
            services.AddSingleton<IFileStorageService, Content.Infrastructure.Storage.CloudflareR2StorageService>();
        }
        else
        {
            services.AddSingleton<IFileStorageService, Content.Infrastructure.Storage.LocalFileStorageService>();
        }
        services.AddSingleton<IRichTextSanitizer, RichTextSanitizer>();
        services.AddSingleton(TimeProvider.System);

        // Content Moderation Pipeline (Fast Heuristic -> DeepSeek AI -> Quarantine & Appeals)
        services.AddHttpClient<Content.Infrastructure.Moderation.IDeepSeekModerationService, Content.Infrastructure.Moderation.DeepSeekModerationService>();
        services.AddHttpClient<Content.Application.Interfaces.INotificationDispatcher, Content.Infrastructure.Moderation.NotificationDispatcher>();
        services.AddScoped<Content.Application.Interfaces.IContentModerationService, Content.Infrastructure.Moderation.ContentModerationService>();
        services.AddHostedService<Content.Infrastructure.Moderation.QuarantineCleanupWorker>();

        services.AddIntegrationEvents<ContentDbContext, Content.Infrastructure.Messaging.IntegrationEventHandler>(configuration, "content-service", "Content", "governance-service", "taxonomy-service");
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
