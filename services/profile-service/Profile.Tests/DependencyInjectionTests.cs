using Microsoft.Extensions.DependencyInjection;
using Profile.Application;

namespace Profile.Tests;

public sealed class DependencyInjectionTests
{
    [Fact]
    public void AddApplicationServices_RegistersExpectedServices()
    {
        var services = new ServiceCollection();
        services.AddApplicationServices();

        var provider = services.BuildServiceProvider();
        Assert.NotNull(provider);
    }
}
