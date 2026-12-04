using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Application.Features.Workouts;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Infrastructure.Persistence;

public sealed class WorkoutRepository(WorkoutTrackerDbContext db) : IWorkoutRepository
{
    public async Task<IReadOnlyList<Workout>> ListAsync(
        Guid userId, int? workoutGroupId, bool includeInactive, CancellationToken cancellationToken) =>
        await db.Workouts.AsNoTracking()
            .Include(workout => workout.WorkoutGroup)
            .Include(workout => workout.Exercises.Where(item => !item.IsRemoved))
                .ThenInclude(item => item.Exercise)
            .Where(workout => workout.WorkoutGroup.UserId == userId
                && (workoutGroupId == null || workout.WorkoutGroupId == workoutGroupId)
                && (includeInactive || workout.IsActive))
            .OrderBy(workout => workout.Order)
            .ThenBy(workout => workout.Id)
            .ToListAsync(cancellationToken);

    public Task<Workout?> FindAsync(Guid userId, int id, CancellationToken cancellationToken) =>
        db.Workouts.AsNoTracking()
            .Include(workout => workout.WorkoutGroup)
            .Include(workout => workout.Exercises.Where(item => !item.IsRemoved))
                .ThenInclude(item => item.Exercise)
            .SingleOrDefaultAsync(
                workout => workout.Id == id && workout.WorkoutGroup.UserId == userId,
                cancellationToken);

    public async Task<IReadOnlyList<Exercise>> FindExercisesAsync(
        Guid userId, IReadOnlyCollection<int> exerciseIds, CancellationToken cancellationToken)
    {
        var ids = exerciseIds.ToArray();
        return await db.Exercises.FromSqlInterpolated(
                $"SELECT exercise.* FROM \"Exercises\" AS exercise JOIN \"MuscleGroups\" AS muscle_group ON muscle_group.\"Id\" = exercise.\"MuscleGroupId\" WHERE exercise.\"Id\" = ANY({ids}) AND muscle_group.\"UserId\" = {userId} FOR SHARE OF exercise")
            .ToListAsync(cancellationToken);
    }

    public async Task<T> WithWorkoutLockAsync<T>(
        Guid userId,
        int workoutId,
        Func<Workout?, Task<T>> action,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.WorkoutGroups.FromSqlInterpolated(
                $"SELECT * FROM \"WorkoutGroups\" WHERE \"Id\" = (SELECT \"WorkoutGroupId\" FROM \"Workouts\" WHERE \"Id\" = {workoutId}) AND \"UserId\" = {userId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        var workout = await db.Workouts
            .Include(item => item.WorkoutGroup)
            .Include(item => item.Exercises.Where(exercise => !exercise.IsRemoved))
                .ThenInclude(item => item.Exercise)
            .SingleOrDefaultAsync(
                item => item.Id == workoutId && item.WorkoutGroup.UserId == userId,
                cancellationToken);
        var result = await action(workout);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<T> WithGroupLockAsync<T>(
        Guid userId,
        int workoutGroupId,
        Func<WorkoutGroup?, Task<T>> action,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.WorkoutGroups.FromSqlInterpolated(
                $"SELECT * FROM \"WorkoutGroups\" WHERE \"Id\" = {workoutGroupId} AND \"UserId\" = {userId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        var group = await db.WorkoutGroups.SingleOrDefaultAsync(
            item => item.Id == workoutGroupId && item.UserId == userId,
            cancellationToken);
        var result = await action(group);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public void Add(Workout workout) => db.Workouts.Add(workout);
    public async Task SaveAsync(CancellationToken cancellationToken) =>
        await db.SaveChangesAsync(cancellationToken);
}
