using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace Profile.API.Middlewares;

// Middleware dự phòng cho logic xác thực JWT tùy chỉnh
public class JwtMiddleware
{
    private readonly RequestDelegate _next;

    public JwtMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    // Chuyển tiếp request sang middleware kế tiếp (chỗ chờ logic xác thực JWT bổ sung nếu cần)
    public async Task Invoke(HttpContext context)
    {
        // Chỗ chờ logic kiểm tra JWT tùy chỉnh
        await _next(context);
    }
}
