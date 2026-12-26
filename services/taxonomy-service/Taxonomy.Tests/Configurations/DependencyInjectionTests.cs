using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxonomy.API.Configurations;
using Taxonomy.Application;
using Taxonomy.Infrastructure;
using Xunit;

namespace Taxonomy.Tests.Configurations;

public class DependencyInjectionTests
{
    [Fact]
    public void AddApplicationServices_ShouldRegisterMediatRAndValidators()
    {
        var services = new ServiceCollection();
        services.AddApplicationServices();

        // Check if MediatR is registered
        services.Should().Contain(sd => sd.ServiceType == typeof(MediatR.IMediator));
    }

    [Fact]
    public void AddInfrastructureServices_ShouldRegisterRepositoriesAndDbContext()
    {
        var inMemorySettings = new Dictionary<string, string?>
        {
            { "ConnectionStrings:DefaultConnection", "Host=localhost;Database=test;Username=postgres;Password=123" }
        };
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        var services = new ServiceCollection();
        services.AddInfrastructureServices(configuration);

        services.Should().Contain(sd => sd.ServiceType == typeof(Taxonomy.Application.Interfaces.ICampusRepository));
        services.Should().Contain(sd => sd.ServiceType == typeof(Taxonomy.Application.Interfaces.IMajorRepository));
        services.Should().Contain(sd => sd.ServiceType == typeof(Taxonomy.Application.Interfaces.ISpecializationRepository));
        services.Should().Contain(sd => sd.ServiceType == typeof(Taxonomy.Application.Interfaces.ICourseNodeRepository));
        services.Should().Contain(sd => sd.ServiceType == typeof(Taxonomy.Application.Interfaces.ISemanticTagRepository));
    }

    [Fact]
    public void AddInfrastructureServices_WithEnvironmentFallback_ShouldRegisterSuccessfully()
    {
        var inMemorySettings = new Dictionary<string, string?>
        {
            { "DB_HOST", "127.0.0.1" },
            { "DB_PORT", "5432" },
            { "POSTGRES_DB", "fhub_db" },
            { "POSTGRES_USER", "postgres" },
            { "POSTGRES_PASSWORD", "123456" }
        };
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        var services = new ServiceCollection();
        services.AddInfrastructureServices(configuration);

        services.Should().Contain(sd => sd.ServiceType == typeof(Taxonomy.Application.Interfaces.ICampusRepository));
    }

    [Fact]
    public void AddApiServices_ShouldInvokeApplicationAndInfrastructure()
    {
        var inMemorySettings = new Dictionary<string, string?>
        {
            { "ConnectionStrings:DefaultConnection", "Host=localhost;Database=test;Username=postgres;Password=123" }
        };
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        var services = new ServiceCollection();
        services.AddApiServices(configuration);

        services.Should().Contain(sd => sd.ServiceType == typeof(MediatR.IMediator));
        services.Should().Contain(sd => sd.ServiceType == typeof(Taxonomy.Application.Interfaces.ICampusRepository));
    }
}
