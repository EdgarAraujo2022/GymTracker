namespace WorkoutTracker.Application.Abstractions;

public interface ITokenIssuer
{
    AccessToken Issue(AccountRecord account, Guid sessionId);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);