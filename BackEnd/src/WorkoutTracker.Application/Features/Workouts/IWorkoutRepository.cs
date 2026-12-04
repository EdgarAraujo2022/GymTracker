using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Features.Workouts;

public interface IWorkoutRepository
{
    Task<IReadOnlyList<Workout>> ListAsync(
        Guid userId, int? workoutGroupId, bool includeInactive, CancellationToken cancellationToken);
    Task<Workout?> FindAsync(Guid userId, int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Exercise>> FindExercisesAsync(
        Guid userId, IReadOnlyCollection<int> exerciseIds, CancellationToken cancellationToken);
    Task<T> WithGroupLockAsync<T>(
        Guid userId, int workoutGroupId, Func<WorkoutGroup?, Task<T>> action, CancellationToken cancellationToken);
    Task<T> WithWorkoutLockAsync<T>(
        Guid userId, int workoutId, Func<Workout?, Task<T>> action, CancellationToken cancellationToken);
    void Add(Workout workout);
    Task SaveAsync(CancellationToken cancellationToken);
}
