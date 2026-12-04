using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Features.MuscleGroups;

public interface IMuscleGroupRepository
{
    Task<IReadOnlyList<MuscleGroup>> ListAsync(Guid userId, bool includeInactive, CancellationToken cancellationToken);
    Task<MuscleGroup?> FindAsync(Guid userId, int id, CancellationToken cancellationToken);
    void Add(MuscleGroup group);
    Task SaveAsync(CancellationToken cancellationToken);
}
