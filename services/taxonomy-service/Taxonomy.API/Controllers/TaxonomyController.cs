using Microsoft.AspNetCore.Mvc;

namespace Taxonomy.API.Controllers;

// Controller kiểm tra kết nối cơ bản của Taxonomy API
[ApiController]
[Route("api/[controller]")]
public class TaxonomyController : ControllerBase
{
    // Endpoint mặc định trả về thông điệp xác nhận dịch vụ đang hoạt động
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { message = "Taxonomy API endpoint placeholder" });
    }
}
