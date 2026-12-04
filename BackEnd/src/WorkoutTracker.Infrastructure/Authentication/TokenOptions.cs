namespace WorkoutTracker.Infrastructure.Authentication;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
}

public sealed class SessionOptions
{
    public const string SectionName = "Session";
    public int IdleTimeoutMinutes { get; set; } = 120;
    public int AbsoluteLifetimeDays { get; set; } = 30;
    public string RefreshCookieName { get; set; } = "workout_tracker_refresh";
}