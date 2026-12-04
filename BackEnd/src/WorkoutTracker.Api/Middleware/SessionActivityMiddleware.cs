using System.Security.Claims;
using WorkoutTracker.Application.Abstractions;

namespace WorkoutTracker.Api.Middleware;

public sealed class SessionActivityMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IRefreshSessionService sessions)
    {
        var path = context.Request.Path;
        if (context.User.Identity?.IsAuthenticated == true
            && !path.StartsWithSegments("/api/auth", StringComparison.OrdinalIgnoreCase))
        {
            var claim = context.User.FindFirstValue("sid");
            if (!Guid.TryParse(claim, out var sessionId)
                || !await sessions.TouchAsync(sessionId, context.RequestAborted))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new Microsoft.AspNetCore.Mvc.ProblemDetails
                {
                    Title = "A sessão expirou ou foi revogada.",
                    Status = StatusCodes.Status401Unauthorized
                }, context.RequestAborted);
                return;
            }
        }

        await next(context);
    }
}