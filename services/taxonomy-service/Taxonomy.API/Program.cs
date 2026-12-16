using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Taxonomy.API.Configurations;
using Taxonomy.API.Middlewares;
using Taxonomy.Application;
using Taxonomy.Infrastructure;
using Taxonomy.Infrastructure.Persistence.Context;

// Nạp biến môi trường từ tệp .env cục bộ nếu tồn tại
EnvLoader.Load();

// Bật chế độ tương thích timestamp cũ cho Npgsql (PostgreSQL)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// Đăng ký Controllers, OpenAPI, HealthChecks và chính sách CORS
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FHubCorsPolicy", policy =>
    {
        policy.WithOrigins(
            "https://fhub.com.vn",
            "https://ops.fhub.com.vn",
            "http://localhost:5173",
            "http://ops.localhost:5173",
            "http://localhost:3000"
        )
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
    });
});

// Cấu hình xác thực JWT Bearer (khóa bí mật, Issuer, Audience và ánh xạ claim)
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = builder.Configuration["JWT_SECRET_KEY"] ?? jwtSection["Key"]
    ?? throw new InvalidOperationException("Configure JWT_SECRET_KEY in environment or appsettings.json.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 64)
    throw new InvalidOperationException("JWT_SECRET_KEY must be at least 64 UTF-8 bytes.");
var jwtIssuer = builder.Configuration["JWT_ISSUER"] ?? jwtSection["Issuer"] ?? "https://api.fhub.com.vn";
var jwtAudience = builder.Configuration["JWT_AUDIENCE"] ?? jwtSection["Audience"] ?? "https://fhub.com.vn";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Giữ nguyên tên claim gốc trong JWT thay vì ánh xạ sang chuẩn ClaimTypes của .NET
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = !string.IsNullOrEmpty(jwtIssuer),
            ValidIssuer = jwtIssuer,
            ValidateAudience = !string.IsNullOrEmpty(jwtAudience),
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = "role",
            NameClaimType = "sub"
        };
    });

builder.Services.AddAuthorization();

// Đăng ký các tầng Clean Architecture (Application và Infrastructure)
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// Middleware xử lý ngoại lệ tập trung trên toàn ứng dụng
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Tự động chạy migration hoặc khởi tạo bảng cơ sở dữ liệu khi khởi động dịch vụ
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<TaxonomyDbContext>();
        if (app.Environment.IsProduction())
        {
            try { context.Database.Migrate(); }
            catch { context.Database.EnsureCreated(); }
        }
        else
        {
            context.Database.EnsureCreated();
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex,
            "Could not automatically initialise PostgreSQL tables. " +
            "Ensure PostgreSQL is running and the connection string is correct.");
    }
}

// Khai báo các endpoint kiểm tra sức khỏe dịch vụ (Health Checks)
app.MapHealthChecks("/health");
app.MapHealthChecks("/api/health/taxonomy");
app.MapHealthChecks("/api/taxonomy/health");

// Chỉ bật OpenAPI và chuyển hướng HTTPS trong môi trường Development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseHttpsRedirection();
}

// Thiết lập pipeline HTTP: CORS -> Xác thực -> Phân quyền -> Ánh xạ Controller
app.UseCors("FHubCorsPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Khai báo partial class Program để WebApplicationFactory có thể truy cập trong integration test
public partial class Program { }
