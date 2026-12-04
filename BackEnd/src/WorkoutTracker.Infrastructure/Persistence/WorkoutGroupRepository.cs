using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Application.Features.WorkoutGroups;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Infrastructure.Persistence;

public sealed class WorkoutGroupRepository(WorkoutTrackerDbContext db) : IWorkoutGroupRepository
{
    public async Task<IReadOnlyList<WorkoutGroup>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.WorkoutGroups.AsNoTracking().Where(group => group.UserId == userId)
            .OrderBy(group => group.Id).ToListAsync(cancellationToken);

    public Task<WorkoutGroup?> FindAsync(Guid userId, int id, CancellationToken cancellationToken) =>
        db.WorkoutGroups.SingleOrDefaultAsync(group => group.UserId == userId && group.Id == id, cancellationToken);

    public Task<WorkoutGroup?> FindCurrentAsync(Guid userId, CancellationToken cancellationToken) =>
        db.WorkoutGroups.SingleOrDefaultAsync(group => group.UserId == userId && group.IsCurrent, cancellationToken);

    public Task<bool> AnyAsync(Guid userId, CancellationToken cancellationToken) =>
        db.WorkoutGroups.AnyAsync(group => group.UserId == userId, cancellationToken);

    public void Add(WorkoutGroup group) => db.WorkoutGroups.Add(group);
    public async Task SaveAsync(CancellationToken cancellationToken) => await db.SaveChangesAsync(cancellationToken);

    public async Task<T> WithUserLockAsync<T>(Guid userId, Func<Task<T>> action, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {userId} FOR UPDATE")
            .SingleAsync(cancellationToken);
        var result = await action();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
