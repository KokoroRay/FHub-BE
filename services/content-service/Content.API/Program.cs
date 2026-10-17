using System.Text;
using Content.API.Configurations;
using Content.API.Middlewares;
using Content.Application.DTOs.Articles;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

// Load local .env file if present
EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(
        new ApiResponse<object>(false, "Invalid request.", null,
            context.ModelState.Where(p => p.Value?.Errors.Count > 0).Select(p => $"Invalid value for {p.Key}.").ToArray(),
            "VALIDATION_ERROR", context.HttpContext.TraceIdentifier));
});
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

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var jwt = builder.Configuration.GetSection("Jwt");
var key = builder.Configuration["JWT_SECRET_KEY"] ?? (!string.IsNullOrWhiteSpace(jwt["Key"]) ? jwt["Key"] : "FHub_Enterprise_Identity_Secret_Key_For_Jwt_Signing_Must_Be_Long_Enough_2026!");
var issuer = builder.Configuration["JWT_ISSUER"] ?? jwt["Issuer"] ?? "https://api.fhub.com.vn";
var audience = builder.Configuration["JWT_AUDIENCE"] ?? jwt["Audience"] ?? "https://fhub.com.vn";
if (string.IsNullOrWhiteSpace(key) || Encoding.UTF8.GetByteCount(key) < 32
    || string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
    throw new InvalidOperationException("Configure Jwt:Key (at least 32 UTF-8 bytes), Jwt:Issuer and Jwt:Audience.");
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
builder.Services.AddAuthorization(options => options.AddPolicy("StudentOrRep", policy =>
    policy.RequireAuthenticatedUser().RequireRole("Student", "SchoolRepresentative")));
var app = builder.Build();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    await response.WriteAsJsonAsync(new ApiResponse<object>(false, response.StatusCode switch
    {
        401 => "Authentication required.", 403 => "Access denied.", 404 => "Resource not found.",
        _ => "Request failed."
    }, null, Code: $"HTTP_{response.StatusCode}", TraceId: context.HttpContext.TraceIdentifier));
});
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
app.MapHealthChecks("/health");
app.MapHealthChecks("/api/health/content");
app.MapHealthChecks("/api/content/health");
app.MapControllers();
app.Run();
public partial class Program { }
