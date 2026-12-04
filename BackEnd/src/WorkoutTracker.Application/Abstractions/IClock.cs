namespace WorkoutTracker.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}