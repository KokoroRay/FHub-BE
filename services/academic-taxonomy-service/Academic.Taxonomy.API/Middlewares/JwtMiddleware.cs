using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace Academic.Taxonomy.API.Middlewares;

public class JwtMiddleware
{
    private readonly RequestDelegate _next;

    public JwtMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context)
    {
        // JWT verification logic placeholder
        await _next(context);
    }
}
