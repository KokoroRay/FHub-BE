using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Identity.API.Configurations;
using Identity.API.Middlewares;
using Identity.Application;
using Identity.Infrastructure;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Persistence.Context;

// Nạp file .env cục bộ nếu có
EnvLoader.Load();

// Bật chế độ tương thích timestamp cũ cho Npgsql (PostgreSQL)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// ── Cấu hình Controllers, OpenAPI, HealthChecks & CORS ─────────────────────────
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

// Cấu hình chính sách CORS cho các frontend domain được phép truy cập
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

// ── Cấu hình xác thực JWT Bearer ──────────────────────────────────────────────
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
        // Giữ nguyên tên claim gốc (sub, role) thay vì tự động map sang URI của Microsoft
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
        options.Events = new JwtBearerEvents
        {
            // Kiểm tra claim "sub" và trạng thái phiên đăng nhập (sid) nếu có trong token
            OnTokenValidated = async ctx =>
            {
                if (!long.TryParse(ctx.Principal?.FindFirst("sub")?.Value, out var id) || id <= 0)
                {
                    ctx.Fail("Invalid subject claim in token.");
                    return;
                }

                var sidClaim = ctx.Principal?.FindFirst("sid")?.Value;
                if (long.TryParse(sidClaim, out var sessionId) && sessionId > 0)
                {
                    var sessionRepo = ctx.HttpContext.RequestServices.GetService<Identity.Application.Interfaces.IUserSessionRepository>();
                    if (sessionRepo != null)
                    {
                        var session = await sessionRepo.GetByIdAsync(sessionId, ctx.HttpContext.RequestAborted);
                        if (session == null || !session.IsActive())
                        {
                            ctx.Fail("Session has been revoked or expired.");
                        }
                    }
                }
            }
        };
    });

// Định nghĩa các policy phân quyền dùng trong controller
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireAuthenticatedUser().RequireRole("Admin"));
    options.AddPolicy("Student", policy => policy.RequireAuthenticatedUser().RequireRole("Student"));
});

// ── Đăng ký các tầng Clean Architecture (Application & Infrastructure) ─────────
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// ── Middleware xử lý ngoại lệ toàn cục ────────────────────────────────────────
app.UseMiddleware<ExceptionHandlingMiddleware>();

// ── Khởi tạo cơ sở dữ liệu & nạp dữ liệu mẫu (Data Seeding) ───────────────────
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<IdentityDbContext>();
        if (app.Environment.IsProduction())
        {
            // Ở môi trường production ưu tiên chạy migration, fallback sang EnsureCreated nếu lỗi
            try { context.Database.Migrate(); }
            catch { context.Database.EnsureCreated(); }
        }
        else
        {
            context.Database.EnsureCreated();
        }

        // Chạy seeder để đảm bảo dữ liệu vai trò và tài khoản mặc định luôn tồn tại
        var seeder = services.GetRequiredService<IdentityDataSeeder>();
        seeder.SeedAsync().GetAwaiter().GetResult();
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex, "Could not automatically initialize PostgreSQL tables or run data seeder. Ensure PostgreSQL is accessible.");
    }
}

// Đăng ký các endpoint kiểm tra sức khỏe dịch vụ (Health Check)
app.MapHealthChecks("/health");
app.MapHealthChecks("/api/health/identity");
app.MapHealthChecks("/api/identity/health");

// Bật OpenAPI và chuyển hướng HTTPS ở môi trường phát triển
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseHttpsRedirection();
}

// Thiết lập pipeline middleware xử lý request HTTP
app.UseCors("FHubCorsPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Mở public partial class Program để hỗ trợ WebApplicationFactory trong integration test
public partial class Program { }
