using Microsoft.AspNetCore.Mvc;

namespace Governance.API.Controllers;

// Controller kiểm tra kết nối mặc định của Governance API
[ApiController]
[Route("api/[controller]")]
public class GovernanceController : ControllerBase
{
    // Endpoint giữ chỗ để kiểm tra dịch vụ Governance đang hoạt động
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { message = "Governance API endpoint placeholder" });
    }
}
