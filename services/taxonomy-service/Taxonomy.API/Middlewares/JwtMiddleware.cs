using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace Taxonomy.API.Middlewares;

// Middleware xử lý xác thực JWT tùy chỉnh (hiện là khung chờ mở rộng)
public class JwtMiddleware
{
    private readonly RequestDelegate _next;

    public JwtMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    // Chuyển tiếp request sang middleware tiếp theo trong pipeline
    public async Task Invoke(HttpContext context)
    {
        // Chỗ chờ bổ sung logic kiểm tra JWT tùy chỉnh nếu cần
        await _next(context);
    }
}
