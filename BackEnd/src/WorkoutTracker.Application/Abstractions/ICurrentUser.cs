namespace WorkoutTracker.Application.Abstractions;

public interface ICurrentUser
{
    Guid? UserId { get; }
    Guid? SessionId { get; }
}