using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Application.Features.MuscleGroups;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Infrastructure.Persistence;

public sealed class MuscleGroupRepository(WorkoutTrackerDbContext db) : IMuscleGroupRepository
{
    public async Task<IReadOnlyList<MuscleGroup>> ListAsync(Guid userId, bool includeInactive, CancellationToken cancellationToken) =>
        await db.MuscleGroups.AsNoTracking()
            .Where(group => (group.UserId == null || group.UserId == userId) && (includeInactive || group.IsActive))
            .OrderBy(group => group.Id).ToListAsync(cancellationToken);

    public Task<MuscleGroup?> FindAsync(Guid userId, int id, CancellationToken cancellationToken) =>
        db.MuscleGroups.SingleOrDefaultAsync(group => (group.UserId == null || group.UserId == userId) && group.Id == id, cancellationToken);

    public void Add(MuscleGroup group) => db.MuscleGroups.Add(group);
    public async Task SaveAsync(CancellationToken cancellationToken) => await db.SaveChangesAsync(cancellationToken);
}
