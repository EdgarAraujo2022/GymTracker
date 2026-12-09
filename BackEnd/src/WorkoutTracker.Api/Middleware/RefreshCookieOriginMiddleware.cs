namespace WorkoutTracker.Api.Middleware;

public sealed class RefreshCookieOriginMiddleware(RequestDelegate next, IConfiguration configuration)
{
    private readonly HashSet<string> _allowedOrigins = configuration
        .GetSection("Cors:AllowedOrigins")
        .Get<string[]>()?
        .ToHashSet(StringComparer.OrdinalIgnoreCase) ?? [];

    public async Task InvokeAsync(HttpContext context)
    {
        var isCookieOperation = HttpMethods.IsPost(context.Request.Method)
            && (context.Request.Path.Equals("/api/auth/refresh", StringComparison.OrdinalIgnoreCase)
                || context.Request.Path.Equals("/api/auth/logout", StringComparison.OrdinalIgnoreCase));
        isCookieOperation |= HttpMethods.IsPost(context.Request.Method)
            && context.Request.Path.Equals("/api/auth/google", StringComparison.OrdinalIgnoreCase);

        if (isCookieOperation
            && (!context.Request.Headers.TryGetValue("Origin", out var origin)
                || !_allowedOrigins.Contains(origin.ToString())))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Title = "A origem da requisição não é permitida.",
                Status = StatusCodes.Status403Forbidden
            }, context.RequestAborted);
            return;
        }

        await next(context);
    }
}