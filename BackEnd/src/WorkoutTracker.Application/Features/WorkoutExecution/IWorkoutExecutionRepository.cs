using WorkoutTracker.Domain.Entities;
using WorkoutExecutionEntity = WorkoutTracker.Domain.Entities.WorkoutExecution;

namespace WorkoutTracker.Application.Features.WorkoutExecution;

public interface IWorkoutExecutionRepository
{
    Task<T> WithWorkoutLockAsync<T>(
        Guid userId, int workoutId, Func<Workout?, Task<T>> action, CancellationToken cancellationToken);
    Task<T> WithExecutionLockAsync<T>(
        Guid userId, int executionId, Func<WorkoutExecutionEntity?, Task<T>> action, CancellationToken cancellationToken);
    Task<WorkoutExecutionEntity?> FindAsync(Guid userId, int executionId, CancellationToken cancellationToken);
    Task<WorkoutExecutionEntity?> FindInProgressAsync(Guid userId, int workoutId, CancellationToken cancellationToken);
    Task<bool> OwnsWorkoutAsync(Guid userId, int workoutId, CancellationToken cancellationToken);
    Task<bool> OwnsExerciseAsync(Guid userId, int exerciseId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ExerciseHistoryResponse>> ListExerciseHistoryAsync(
        Guid userId, int exerciseId, CancellationToken cancellationToken);
    void Add(WorkoutExecutionEntity execution);
    void Remove(WorkoutExecutionEntity execution);
    Task SaveAsync(CancellationToken cancellationToken);
}
