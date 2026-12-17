using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Application.Features.Home;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Infrastructure.Persistence;

public sealed class HomeRepository(WorkoutTrackerDbContext db) : IHomeRepository
{
    public Task<WorkoutGroup?> GetCurrentGroupAsync(Guid userId, CancellationToken cancellationToken) =>
        db.WorkoutGroups.AsNoTracking()
            .SingleOrDefaultAsync(group => group.UserId == userId && group.IsCurrent, cancellationToken);

    public async Task<IReadOnlyList<HomeWorkoutData>> ListActiveWorkoutsAsync(
        int workoutGroupId, CancellationToken cancellationToken) =>
        await db.Workouts.AsNoTracking()
            .Where(workout => workout.WorkoutGroupId == workoutGroupId && workout.IsActive)
            .OrderBy(workout => workout.Order)
            .ThenBy(workout => workout.Id)
            .Select(workout => new HomeWorkoutData(
                workout.Id,
                workout.Name,
                workout.Description,
                workout.Order,
                workout.Exercises.Count(item => !item.IsRemoved)))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<HomeCycleExecutionData>> ListCycleCompletionsAsync(
        Guid userId,
        int workoutGroupId,
        int cycleNumber,
        CancellationToken cancellationToken) =>
        await db.WorkoutExecutions.AsNoTracking()
            .Where(execution => execution.Workout.WorkoutGroupId == workoutGroupId
                && execution.Workout.WorkoutGroup.UserId == userId
                && execution.CycleNumber == cycleNumber)
            .Select(execution => new HomeCycleExecutionData(
                execution.Id, execution.WorkoutId, execution.Status, execution.FinishedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<HomeCalendarData>> ListCalendarAsync(
        Guid userId,
        DateTimeOffset fromInclusive,
        DateTimeOffset toExclusive,
        CancellationToken cancellationToken)
    {
        var workouts = await db.WorkoutExecutions.AsNoTracking()
            .Where(execution => execution.Workout.WorkoutGroup.UserId == userId
                && execution.Status == WorkoutExecutionStatus.Completed
                && execution.FinishedAt >= fromInclusive
                && execution.FinishedAt < toExclusive)
            .OrderBy(execution => execution.FinishedAt)
            .Select(execution => new HomeCalendarData(
                execution.Id, execution.WorkoutNameSnapshot, execution.FinishedAt!.Value))
            .ToListAsync(cancellationToken);
        var cardio = await db.CardioExecutions.AsNoTracking()
            .Where(execution => execution.UserId == userId && execution.FinishedAt >= fromInclusive && execution.FinishedAt < toExclusive)
            .Select(execution => new HomeCalendarData(execution.Id, execution.ExerciseName, execution.FinishedAt!.Value, "Cardio"))
            .ToListAsync(cancellationToken);
        return workouts.Concat(cardio).OrderBy(item => item.CompletedAt).ToList();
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

    public Task<bool> HasActiveExecutionAsync(int workoutGroupId, CancellationToken cancellationToken) =>
        db.WorkoutExecutions.AnyAsync(
            execution => execution.Workout.WorkoutGroupId == workoutGroupId
                && execution.Status == WorkoutExecutionStatus.InProgress,
            cancellationToken);

    // Os ciclos começam em 1; o ciclo 0 identifica execuções anteriores a um reset.
    public async Task DetachExecutionsFromCyclesAsync(int workoutGroupId, CancellationToken cancellationToken) =>
        await db.WorkoutExecutions
            .Where(execution => execution.Workout.WorkoutGroupId == workoutGroupId && execution.CycleNumber != 0)
            .ExecuteUpdateAsync(setters => setters.SetProperty(execution => execution.CycleNumber, 0), cancellationToken);

    public async Task SaveAsync(CancellationToken cancellationToken) =>
        await db.SaveChangesAsync(cancellationToken);
}
