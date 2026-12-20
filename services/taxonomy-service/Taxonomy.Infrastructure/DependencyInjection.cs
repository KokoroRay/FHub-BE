using FHub.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxonomy.Application.Interfaces;
using Taxonomy.Infrastructure.Persistence.Context;
using Taxonomy.Infrastructure.Persistence.Repositories;

namespace Taxonomy.Infrastructure;

// Lớp mở rộng đăng ký các dịch vụ tầng Infrastructure (DbContext, Repository, Integration Events)
public static class DependencyInjection
{
    // Đăng ký kết nối PostgreSQL, các repository và hệ thống sự kiện tích hợp cho Taxonomy service
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Đọc chuỗi kết nối từ cấu hình hoặc tự ghép từ biến môi trường nếu chưa khai báo DefaultConnection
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

        // Cấu hình EF Core sử dụng PostgreSQL với bảng lịch sử migration riêng trong schema Taxonomy
        services.AddDbContext<TaxonomyDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "Taxonomy")));

        // Đăng ký các repository theo vòng đời Scoped
        services.AddScoped<ICampusRepository, CampusRepository>();
        services.AddScoped<IMajorRepository, MajorRepository>();
        services.AddScoped<ISpecializationRepository, SpecializationRepository>();
        services.AddScoped<Taxonomy.Application.Interfaces.ICourseNodeRepository, CourseNodeRepository>();
        services.AddScoped<Taxonomy.Application.Interfaces.ISemanticTagRepository, SemanticTagRepository>();

        // Đăng ký cơ chế xuất/nhận sự kiện tích hợp giữa taxonomy-service và content-service
        services.AddIntegrationEvents<TaxonomyDbContext, Taxonomy.Infrastructure.Messaging.IntegrationEventHandler>(configuration, "taxonomy-service", "Taxonomy", "content-service");
        return services;
    }
}
