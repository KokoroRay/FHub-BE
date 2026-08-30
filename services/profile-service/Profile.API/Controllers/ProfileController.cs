using Microsoft.AspNetCore.Mvc;

namespace Profile.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProfileController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { message = "Profile API endpoint placeholder" });
    }
}
