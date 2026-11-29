using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace Content.API.Middlewares;

// Middleware giữ chỗ cho logic xử lý JWT tùy chỉnh (hiện tại xác thực JWT được xử lý qua AddJwtBearer)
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
        // Giữ chỗ cho logic kiểm tra JWT bổ sung nếu cần
        await _next(context);
    }
}
