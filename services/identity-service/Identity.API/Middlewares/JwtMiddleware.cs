using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace Identity.API.Middlewares;

// Middleware dự phòng cho bước kiểm tra JWT tùy chỉnh trong pipeline HTTP
public class JwtMiddleware
{
    private readonly RequestDelegate _next;

    public JwtMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    // Chuyển tiếp request sang middleware tiếp theo (xác thực JWT hiện do ASP.NET Core JwtBearer đảm nhiệm)
    public async Task Invoke(HttpContext context)
    {
        // Chỗ chờ bổ sung logic xác thực JWT tùy chỉnh nếu cần
        await _next(context);
    }
}
