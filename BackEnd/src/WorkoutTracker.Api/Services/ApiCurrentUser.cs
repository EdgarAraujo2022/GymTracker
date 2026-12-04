using System.Security.Claims;
using WorkoutTracker.Application.Abstractions;

namespace WorkoutTracker.Api.Services;

public sealed class ApiCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public Guid? UserId => Guid.TryParse(Principal?.FindFirst("sub")?.Value, out var userId) ? userId : null;

    public Guid? SessionId => Guid.TryParse(Principal?.FindFirst("sid")?.Value, out var sessionId) ? sessionId : null;
}