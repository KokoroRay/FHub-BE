using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

// Controller giữ chỗ kiểm tra kết nối cơ bản của Content API
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ContentController : ControllerBase
{
    // Trả về phản hồi kiểm tra endpoint mặc định
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { message = "Content API endpoint placeholder" });
    }
}
