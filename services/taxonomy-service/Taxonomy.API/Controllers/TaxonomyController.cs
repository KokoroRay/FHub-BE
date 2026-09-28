using Microsoft.AspNetCore.Mvc;

namespace Taxonomy.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TaxonomyController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { message = "Taxonomy API endpoint placeholder" });
    }
}
