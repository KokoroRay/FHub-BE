using Microsoft.AspNetCore.Mvc;

namespace Identity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StaffController : ControllerBase
{
    [HttpGet]
    public IActionResult GetStaff()
    {
        return Ok(new[] { "Staff1", "Staff2" });
    }
}
