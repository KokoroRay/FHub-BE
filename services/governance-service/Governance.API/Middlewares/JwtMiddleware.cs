using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace Governance.API.Middlewares;

// Middleware giữ chỗ cho xử lý xác thực JWT tùy chỉnh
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
        // Chỗ đặt logic xác thực JWT bổ sung nếu cần
        await _next(context);
    }
}
