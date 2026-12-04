using WorkoutTracker.Application.Abstractions;

namespace WorkoutTracker.Infrastructure.Services;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}