using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Profile.Application.Mappings;

namespace Profile.Tests.Helpers;

/// <summary>Tạo IMapper thực tế để dùng trong unit tests (không mock).</summary>
public static class MapperHelper
{
    public static IMapper Create()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAutoMapper(cfg => cfg.AddMaps(typeof(MappingProfile).Assembly));
        return services.BuildServiceProvider().GetRequiredService<IMapper>();
    }
}
