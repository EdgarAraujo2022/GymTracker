namespace WorkoutTracker.Application.Abstractions;

public interface IRefreshSessionService
{
    Task<RefreshSessionGrant> CreateAsync(Guid userId, string? userAgent, string? ipAddress, CancellationToken cancellationToken);
    Task<RefreshSessionGrant?> RotateAsync(string refreshToken, string? userAgent, string? ipAddress, CancellationToken cancellationToken);
    Task RevokeAsync(string? refreshToken, CancellationToken cancellationToken);
    Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken);
    Task RevokeAllAsync(Guid userId, Guid? exceptSessionId, CancellationToken cancellationToken);
    Task<bool> TouchAsync(Guid sessionId, CancellationToken cancellationToken);
}

public sealed record RefreshSessionGrant(
    Guid UserId,
    Guid SessionId,
    string RefreshToken,
    DateTimeOffset IdleExpiresAt,
    DateTimeOffset AbsoluteExpiresAt);