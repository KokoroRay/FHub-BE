using Microsoft.AspNetCore.Mvc;

namespace Academic.Taxonomy.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AcademicTaxonomyController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { message = "AcademicTaxonomy API endpoint placeholder" });
    }
}
