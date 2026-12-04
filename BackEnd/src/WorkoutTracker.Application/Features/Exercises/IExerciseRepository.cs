using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Features.Exercises;

public interface IExerciseRepository
{
    Task<IReadOnlyList<Exercise>> ListAsync(Guid userId, bool includeInactive, CancellationToken cancellationToken);
    Task<Exercise?> FindAsync(Guid userId, int id, CancellationToken cancellationToken);
    void Add(Exercise exercise);
    Task SaveAsync(CancellationToken cancellationToken);
    Task<T> WithMuscleGroupLockAsync<T>(
        Guid userId, int muscleGroupId, Func<MuscleGroup?, Task<T>> action, CancellationToken cancellationToken);
}
