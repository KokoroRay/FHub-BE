using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Profile.API.Middlewares;
using Profile.Application;
using Profile.Infrastructure;
using Profile.Infrastructure.Persistence.Context;
using System.Text;

// Nạp biến môi trường từ file .env cục bộ nếu có
Profile.API.EnvLoader.Load();

// Bật chế độ timestamp tương thích ngược cho Npgsql (PostgreSQL)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// Đăng ký Controllers, OpenAPI, HealthChecks và cấu hình CORS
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

// Cấu hình xác thực JWT Bearer (ưu tiên biến môi trường, dự phòng appsettings.json)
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
        // Giữ nguyên tên claim gốc (sub, role) thay vì tự động ánh xạ sang URI dài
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

// Đăng ký các dịch vụ của tầng Application và Infrastructure
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// Đăng ký middleware xử lý ngoại lệ tập trung (trả về ProblemDetails chuẩn RFC 7807)
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Tự động khởi tạo/cập nhật schema PostgreSQL khi ứng dụng khởi động
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ProfileDbContext>();
        if (app.Environment.IsProduction())
        {
            // Ở môi trường Production ưu tiên chạy Migration, dự phòng EnsureCreated nếu chưa có migration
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
            "Could not automatically initialize PostgreSQL tables. " +
            "Ensure PostgreSQL is running and the connection string is correct.");
    }
}

// Khai báo các endpoint kiểm tra sức khỏe (health check)
app.MapHealthChecks("/health");
app.MapHealthChecks("/api/health/profile");
app.MapHealthChecks("/api/profile/health");

// Bật OpenAPI và chuyển hướng HTTPS trong môi trường Development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseHttpsRedirection();
}

// Cấu hình pipeline xử lý HTTP request (CORS -> Xác thực -> Phân quyền -> Controller)
app.UseCors("FHubCorsPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Cho phép WebApplicationFactory dùng trong integration tests
public partial class Program { }
