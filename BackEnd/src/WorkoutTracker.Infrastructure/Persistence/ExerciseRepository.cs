using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Application.Features.Exercises;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Infrastructure.Persistence;

public sealed class ExerciseRepository(WorkoutTrackerDbContext db) : IExerciseRepository
{
    public async Task<IReadOnlyList<Exercise>> ListAsync(Guid userId, bool includeInactive, CancellationToken cancellationToken) =>
        await db.Exercises.AsNoTracking().Include(exercise => exercise.MuscleGroup)
            .Where(exercise => (exercise.UserId == null || exercise.UserId == userId) && (includeInactive || exercise.IsActive))
            .OrderBy(exercise => exercise.Id).ToListAsync(cancellationToken);

    public Task<Exercise?> FindAsync(Guid userId, int id, CancellationToken cancellationToken) =>
        db.Exercises.Include(exercise => exercise.MuscleGroup)
            .SingleOrDefaultAsync(exercise => exercise.Id == id && (exercise.UserId == null || exercise.UserId == userId), cancellationToken);

    public void Add(Exercise exercise) => db.Exercises.Add(exercise);
    public async Task SaveAsync(CancellationToken cancellationToken) => await db.SaveChangesAsync(cancellationToken);

    public async Task<T> WithMuscleGroupLockAsync<T>(
        Guid userId, int muscleGroupId, Func<MuscleGroup?, Task<T>> action, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var group = await db.MuscleGroups
            .FromSqlInterpolated($"SELECT * FROM \"MuscleGroups\" WHERE \"Id\" = {muscleGroupId} AND (\"UserId\" IS NULL OR \"UserId\" = {userId}) FOR UPDATE")
            .AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        var result = await action(group);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
