using Microsoft.AspNetCore.Mvc;

namespace Governance.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GovernanceController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { message = "Governance API endpoint placeholder" });
    }
}
