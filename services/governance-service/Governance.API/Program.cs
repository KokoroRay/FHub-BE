using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Governance.API.Middlewares;
using Governance.Application;
using Governance.Infrastructure;
using Governance.Infrastructure.Persistence.Context;

// Load local .env file if present
Governance.API.EnvLoader.Load();

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// ── Controllers, OpenAPI, HealthChecks & CORS ─────────────────────────────────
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

// ── Authentication (JWT Bearer) ───────────────────────────────────────────────
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = !string.IsNullOrWhiteSpace(builder.Configuration["JWT_SECRET_KEY"])
    ? builder.Configuration["JWT_SECRET_KEY"]!
    : (!string.IsNullOrWhiteSpace(jwtSection["Key"])
        ? jwtSection["Key"]!
        : "FHub_Enterprise_Identity_Secret_Key_For_Jwt_Signing_Must_Be_Long_Enough_2026!");
var jwtIssuer = builder.Configuration["JWT_ISSUER"] ?? jwtSection["Issuer"] ?? "https://api.fhub.com.vn";
var jwtAudience = builder.Configuration["JWT_AUDIENCE"] ?? jwtSection["Audience"] ?? "https://fhub.com.vn";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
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
            OnTokenValidated = ctx =>
            {
                if (!long.TryParse(ctx.Principal?.FindFirst("sub")?.Value, out var id) || id <= 0)
                    ctx.Fail("Invalid subject.");
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Moderator", policy =>
        policy.RequireAuthenticatedUser().RequireRole("CommunityModerator", "Moderator", "Admin"));
    options.AddPolicy("ModeratorOrAdmin", policy =>
        policy.RequireAuthenticatedUser().RequireRole("CommunityModerator", "Moderator", "Admin"));
});

// ── Clean Architecture Layers ─────────────────────────────────────────────────
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// ── Global Exception Handler ──────────────────────────────────────────────────
app.UseMiddleware<ExceptionHandlingMiddleware>();

// ── Database initialization ───────────────────────────────────────────────────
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

app.MapHealthChecks("/health");
app.MapHealthChecks("/api/health/governance");
app.MapHealthChecks("/api/governance/health");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseHttpsRedirection();
}

app.UseCors("FHubCorsPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Accessible for WebApplicationFactory in integration tests
public partial class Program { }
