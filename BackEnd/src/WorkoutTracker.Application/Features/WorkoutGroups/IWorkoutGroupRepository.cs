using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Features.WorkoutGroups;

public interface IWorkoutGroupRepository
{
    Task<IReadOnlyList<WorkoutGroup>> ListAsync(Guid userId, CancellationToken cancellationToken);
    Task<WorkoutGroup?> FindAsync(Guid userId, int id, CancellationToken cancellationToken);
    Task<WorkoutGroup?> FindCurrentAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> AnyAsync(Guid userId, CancellationToken cancellationToken);
    void Add(WorkoutGroup group);
    Task SaveAsync(CancellationToken cancellationToken);
    Task<T> WithUserLockAsync<T>(Guid userId, Func<Task<T>> action, CancellationToken cancellationToken);
}
