using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Taxonomy.Application.Mappings;

namespace Taxonomy.Tests.Helpers;

/// <summary>
/// Provides a pre-configured AutoMapper instance for unit tests.
/// Uses the same DI-based registration path as production (AddAutoMapper with AddMaps).
/// </summary>
public static class MapperHelper
{
    private static readonly Lazy<IMapper> _instance = new(BuildMapper);

    /// <summary>Returns a shared, thread-safe mapper instance (one per test process).</summary>
    public static IMapper Create() => _instance.Value;

    private static IMapper BuildMapper()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.AddConsole());
        services.AddAutoMapper(cfg => cfg.AddMaps(typeof(CourseNodeMappingProfile).Assembly));
        var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IMapper>();
    }
}
