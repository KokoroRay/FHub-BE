using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Taxonomy.API.Controllers;
using Xunit;

namespace Taxonomy.UnitTests.Controllers;

public class TaxonomyControllerTests
{
    [Fact]
    public void Get_ShouldReturnOkWithPlaceholderMessage()
    {
        var controller = new TaxonomyController();

        var result = controller.Get() as OkObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);
        result.Value.Should().NotBeNull();
    }
}
