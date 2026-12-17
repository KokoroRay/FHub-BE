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

// Cấu hình đăng ký Dependency Injection cho tầng Infrastructure và Application
public static class DependencyInjection
{
    // Đăng ký DbContext, các Repository, dịch vụ lưu trữ, kiểm duyệt và messaging
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // DB_V3 dùng timestamp without time zone nên ép múi giờ kết nối về UTC để đồng bộ với ứng dụng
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

        // Cấu hình PostgreSQL DbContext với bảng lịch sử migration riêng trong schema Content
        services.AddDbContext<ContentDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Content")));

        // Đăng ký các Repository truy xuất dữ liệu theo từng loại nội dung
        services.AddScoped<IArticleRepository, ArticleRepository>();
        services.AddScoped<IStudyMaterialRepository, StudyMaterialRepository>();
        services.AddScoped<IWorkflowRepository, WorkflowRepository>();
        services.AddScoped<ISeriesRepository, SeriesRepository>();
        services.AddScoped<ICourseReviewRepository, CourseReviewRepository>();
        services.AddScoped<IQuestionRepository, QuestionRepository>();
        services.AddScoped<IAnswerRepository, AnswerRepository>();
        // Chọn dịch vụ lưu trữ file: ưu tiên AWS S3 nếu có cấu hình, ngược lại dùng ổ đĩa cục bộ
        var awsBucketName = configuration["AWS_S3_BUCKET_NAME"] ?? configuration["AWS:S3:BucketName"];
        var awsAccessKeyId = configuration["AWS_ACCESS_KEY_ID"] ?? configuration["AWS:AccessKeyId"];
        if (!string.IsNullOrWhiteSpace(awsBucketName) && !string.IsNullOrWhiteSpace(awsAccessKeyId))
        {
            services.AddSingleton<IFileStorageService, Content.Infrastructure.Storage.AwsS3StorageService>();
        }
        else
        {
            services.AddSingleton<IFileStorageService, Content.Infrastructure.Storage.LocalFileStorageService>();
        }
        // Đăng ký bộ lọc HTML an toàn và TimeProvider hệ thống
        services.AddSingleton<IRichTextSanitizer, RichTextSanitizer>();
        services.AddSingleton(TimeProvider.System);

        // Pipeline kiểm duyệt nội dung (Quét heuristic nhanh -> AI Malicious Backlink Detector -> OpenAI omni-moderation-latest -> Cách ly & khiếu nại)
        services.AddHttpClient<Content.Infrastructure.Moderation.IBacklinkModerationService, Content.Infrastructure.Moderation.BacklinkModerationService>();
        services.AddHttpClient<Content.Infrastructure.Moderation.ITextModerationService, Content.Infrastructure.Moderation.OpenAiModerationService>();
        services.AddHttpClient<Content.Application.Interfaces.IImageModerationService, Content.Infrastructure.Moderation.OpenAiModerationService>();
        services.AddHttpClient<Content.Application.Interfaces.INotificationDispatcher, Content.Infrastructure.Moderation.NotificationDispatcher>();
        services.AddScoped<Content.Application.Interfaces.IContentModerationService, Content.Infrastructure.Moderation.ContentModerationService>();
        services.AddHostedService<Content.Infrastructure.Moderation.QuarantineCleanupWorker>();

        // Đăng ký hạ tầng sự kiện tích hợp (Outbox/Inbox) kết nối với governance-service và taxonomy-service
        services.AddIntegrationEvents<ContentDbContext, Content.Infrastructure.Messaging.IntegrationEventHandler>(configuration, "content-service", "Content", "governance-service", "taxonomy-service");
        return services;
    }

    // Đăng ký MediatR, pipeline validation và các FluentValidator của tầng Application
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
