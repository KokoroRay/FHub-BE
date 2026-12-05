using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Governance.API.Middlewares;
using Governance.Application;
using Governance.Infrastructure;
using Governance.Infrastructure.Persistence.Context;

// Nạp file .env cục bộ nếu tồn tại
Governance.API.EnvLoader.Load();

// Bật chế độ timestamp legacy của Npgsql để tương thích với kiểu DateTime cũ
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

// Cấu hình xác thực JWT Bearer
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
        // Giữ nguyên tên claim gốc từ JWT (không ánh xạ sang claim mặc định của Microsoft)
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
            // Kiểm tra claim "sub" phải là số nguyên dương hợp lệ sau khi xác thực token
            OnTokenValidated = ctx =>
            {
                if (!long.TryParse(ctx.Principal?.FindFirst("sub")?.Value, out var id) || id <= 0)
                    ctx.Fail("Invalid subject.");
                return Task.CompletedTask;
            }
        };
    });

// Cấu hình chính sách phân quyền cho Moderator và Admin
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Moderator", policy =>
        policy.RequireAuthenticatedUser().RequireRole("CommunityModerator", "Moderator", "Admin"));
    options.AddPolicy("ModeratorOrAdmin", policy =>
        policy.RequireAuthenticatedUser().RequireRole("CommunityModerator", "Moderator", "Admin"));
});

// Đăng ký các dịch vụ của tầng Application và Infrastructure theo Clean Architecture
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// Middleware xử lý ngoại lệ toàn cục
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Khởi tạo cơ sở dữ liệu và seed tài khoản quản trị mặc định nếu chưa có
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<GovernanceDbContext>();
        if (app.Environment.IsProduction())
        {
            try { context.Database.Migrate(); }
            catch { context.Database.EnsureCreated(); }
        }
        else
        {
            context.Database.EnsureCreated();
        }

        // Tạo dữ liệu mẫu cho bảng GovernanceAccounts khi bảng còn trống
        if (!context.GovernanceAccounts.Any())
        {
            context.GovernanceAccounts.AddRange(
                new Governance.Domain.Entities.GovernanceAccount { StaffId = 1, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                new Governance.Domain.Entities.GovernanceAccount { StaffId = 2, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                new Governance.Domain.Entities.GovernanceAccount { StaffId = 5, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
            );
            context.SaveChanges();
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

// Ánh xạ các endpoint kiểm tra sức khỏe dịch vụ (Health Checks)
app.MapHealthChecks("/health");
app.MapHealthChecks("/api/health/governance");
app.MapHealthChecks("/api/governance/health");

// Bật OpenAPI và chuyển hướng HTTPS trong môi trường Development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseHttpsRedirection();
}

// Cấu hình pipeline xử lý HTTP request
app.UseCors("FHubCorsPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Khai báo partial để WebApplicationFactory truy cập trong integration test
public partial class Program { }
