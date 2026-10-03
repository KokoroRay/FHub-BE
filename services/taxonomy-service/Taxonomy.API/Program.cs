using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Taxonomy.API.Configurations;
using Taxonomy.API.Middlewares;
using Taxonomy.Application;
using Taxonomy.Infrastructure;
using Taxonomy.Infrastructure.Persistence.Context;

// Load local .env file if present
EnvLoader.Load();

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// ── Controllers & OpenAPI ────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

// ── Authentication (JWT Bearer) ──────────────────────────────────────────────
// The API Gateway validates tokens; this service trusts the forwarded claims.
// Configure JwtBearerOptions to validate audience & issuer if running standalone.
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = !string.IsNullOrWhiteSpace(builder.Configuration["JWT_SECRET_KEY"])
    ? builder.Configuration["JWT_SECRET_KEY"]!
    : (!string.IsNullOrWhiteSpace(jwtSection["Key"])
        ? jwtSection["Key"]!
        : "FHub_Enterprise_Identity_Secret_Key_For_Jwt_Signing_Must_Be_Long_Enough_2026!");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = !string.IsNullOrEmpty(jwtSection["Issuer"]),
            ValidIssuer = jwtSection["Issuer"],
            ValidateAudience = !string.IsNullOrEmpty(jwtSection["Audience"]),
            ValidAudience = jwtSection["Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();

// ── Clean Architecture Layers ────────────────────────────────────────────────
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// Global Exception Handler
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Auto-create database tables on startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<TaxonomyDbContext>();
        context.Database.EnsureCreated();
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex,
            "Could not automatically initialise PostgreSQL tables. " +
            "Ensure PostgreSQL is running and the connection string is correct.");
    }
}

// ── Middleware Pipeline ───────────────────────────────────────────────────────
app.MapHealthChecks("/health");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Make Program class accessible for WebApplicationFactory in integration tests
public partial class Program { }
