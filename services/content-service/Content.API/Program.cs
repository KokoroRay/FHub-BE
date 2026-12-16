using System.Text;
using Content.API.Configurations;
using Content.API.Middlewares;
using Content.Application.DTOs.Articles;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

// Nạp biến môi trường từ file .env cục bộ nếu có
EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);
// Đăng ký Controller và chuẩn hóa phản hồi lỗi validation theo định dạng ApiResponse
builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(
        new ApiResponse<object>(false, "Invalid request.", null,
            context.ModelState.Where(p => p.Value?.Errors.Count > 0).Select(p => $"Invalid value for {p.Key}.").ToArray(),
            "VALIDATION_ERROR", context.HttpContext.TraceIdentifier));
});
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

// Cấu hình chính sách CORS cho các domain frontend của FHub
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

// Đăng ký các dịch vụ tầng Application và Infrastructure
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

// Đọc và kiểm tra cấu hình xác thực JWT (khóa bí mật tối thiểu 64 byte UTF-8)
/*
 * LUỒNG XÁC THỰC JWT TOKEN - MICROSERVICE .NET (STATELESS, TỪ TRÊN XUỐNG DƯỚI):
 * 1. Service đọc cùng `JWT_SECRET_KEY`, `JWT_ISSUER`, `JWT_AUDIENCE` với `identity-service` (không cần gọi sang identity-service mỗi request).
 * 2. `AddJwtBearer` kiểm tra chữ ký HMAC-SHA256, Issuer, Audience, thời hạn `exp` (ClockSkew = 30s), giữ nguyên tên claim (`MapInboundClaims = false`, `sub`, `role`).
 * 3. `OnTokenValidated` kiểm tra bắt buộc claim `sub` phải là số nguyên dương (> 0), nếu không sẽ reject `401`.
 * 4. `UseAuthentication()` -> `UseAuthorization()` đối chiếu claim `role` với `[Authorize(Policy/Roles = ...)]` trước khi cho vào Controller.
 */
var jwt = builder.Configuration.GetSection("Jwt");
var key = builder.Configuration["JWT_SECRET_KEY"] ?? jwt["Key"];
var issuer = builder.Configuration["JWT_ISSUER"] ?? jwt["Issuer"] ?? "https://api.fhub.com.vn";
var audience = builder.Configuration["JWT_AUDIENCE"] ?? jwt["Audience"] ?? "https://fhub.com.vn";
if (string.IsNullOrWhiteSpace(key) || Encoding.UTF8.GetByteCount(key) < 64
    || string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
    throw new InvalidOperationException("Configure Jwt:Key (at least 64 UTF-8 bytes), Jwt:Issuer and Jwt:Audience.");
// Thiết lập xác thực JWT Bearer và kiểm tra claim "sub" hợp lệ sau khi giải mã token
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        ValidateIssuer = true, ValidIssuer = issuer,
        ValidateAudience = true, ValidAudience = audience,
        ValidateLifetime = true, RequireExpirationTime = true,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        RoleClaimType = "role", NameClaimType = "sub", ClockSkew = TimeSpan.FromSeconds(30)
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = ctx =>
        {
            if (!long.TryParse(ctx.Principal?.FindFirst("sub")?.Value, out var id) || id <= 0)
                ctx.Fail("Invalid subject.");
            return Task.CompletedTask;
        }
    };
});
// Đăng ký policy phân quyền dùng chung cho Student và SchoolRepresentative
builder.Services.AddAuthorization(options => options.AddPolicy("StudentOrRep", policy =>
    policy.RequireAuthenticatedUser().RequireRole("Student", "SchoolRepresentative")));
var app = builder.Build();
// Middleware xử lý ngoại lệ tập trung trên toàn bộ pipeline
app.UseMiddleware<ExceptionHandlingMiddleware>();
// Chuẩn hóa JSON trả về cho các mã lỗi HTTP (401, 403, 404, v.v.)
app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    await response.WriteAsJsonAsync(new ApiResponse<object>(false, response.StatusCode switch
    {
        401 => "Authentication required.", 403 => "Access denied.", 404 => "Resource not found.",
        _ => "Request failed."
    }, null, Code: $"HTTP_{response.StatusCode}", TraceId: context.HttpContext.TraceIdentifier));
});
// Gắn các header bảo mật cơ bản (chống cache và chống MIME sniffing) cho mọi response
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await next();
});
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseCors("FHubCorsPolicy");
app.UseAuthentication();
app.UseAuthorization();
// Đăng ký các endpoint kiểm tra sức khỏe (health check) của service
app.MapHealthChecks("/health");
app.MapHealthChecks("/api/health/content");
app.MapHealthChecks("/api/content/health");
app.MapControllers();
// Khởi tạo database và chạy migration/seed dữ liệu trước khi nhận request
await Content.Infrastructure.Persistence.Context.ContentDbInitializer.InitializeAsync(app.Services);
app.Run();
// Khai báo partial class để hỗ trợ Integration Test với WebApplicationFactory
public partial class Program { }
