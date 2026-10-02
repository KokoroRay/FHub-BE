using AutoMapper;
using Governance.Application.Mappings;
using Microsoft.Extensions.DependencyInjection;

namespace Governance.Tests.Helpers;

/// <summary>
/// Provides a fully-configured IMapper for use in unit tests.
/// Uses a real DI container so AutoMapper 16.x extension methods work correctly.
/// </summary>
public static class MapperHelper
{
    public static IMapper Create()
    {
        var services = new ServiceCollection();
        services.AddLogging(); // Required by AutoMapper 16.x
        services.AddAutoMapper(cfg => cfg.AddMaps(typeof(GovernanceMappingProfile).Assembly));
        var sp = services.BuildServiceProvider();
        return sp.GetRequiredService<IMapper>();
    }
}
