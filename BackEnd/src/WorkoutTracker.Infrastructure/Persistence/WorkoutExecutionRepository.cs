using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Application.Features.WorkoutExecution;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Infrastructure.Persistence;

public sealed class WorkoutExecutionRepository(WorkoutTrackerDbContext db) : IWorkoutExecutionRepository
{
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
            .Include(item => item.Exercises)
                .ThenInclude(item => item.Exercise)
            .SingleOrDefaultAsync(
                item => item.Id == workoutId && item.WorkoutGroup.UserId == userId,
                cancellationToken);
        var result = await action(workout);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<T> WithExecutionLockAsync<T>(
        Guid userId,
        int executionId,
        Func<WorkoutExecution?, Task<T>> action,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.WorkoutExecutions.FromSqlInterpolated(
                $"SELECT execution.* FROM \"WorkoutExecutions\" AS execution JOIN \"Workouts\" AS workout ON workout.\"Id\" = execution.\"WorkoutId\" JOIN \"WorkoutGroups\" AS workout_group ON workout_group.\"Id\" = workout.\"WorkoutGroupId\" WHERE execution.\"Id\" = {executionId} AND workout_group.\"UserId\" = {userId} FOR UPDATE OF execution")
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        var execution = await FindTrackedAsync(userId, executionId, cancellationToken);
        var result = await action(execution);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public Task<WorkoutExecution?> FindAsync(Guid userId, int executionId, CancellationToken cancellationToken) =>
        QueryExecution(userId, executionId, tracking: false).SingleOrDefaultAsync(cancellationToken);

    public Task<WorkoutExecution?> FindInProgressAsync(Guid userId, int workoutId, CancellationToken cancellationToken) =>
        QueryExecution(userId, null, tracking: true)
            .SingleOrDefaultAsync(
                execution => execution.WorkoutId == workoutId
                    && execution.Status == WorkoutExecutionStatus.InProgress,
                cancellationToken);

    public void Add(WorkoutExecution execution) => db.WorkoutExecutions.Add(execution);

    public void Remove(WorkoutExecution execution) => db.WorkoutExecutions.Remove(execution);

    public Task<bool> OwnsWorkoutAsync(Guid userId, int workoutId, CancellationToken cancellationToken) =>
        db.Workouts.AnyAsync(item => item.Id == workoutId && item.WorkoutGroup.UserId == userId, cancellationToken);

    public Task<bool> OwnsExerciseAsync(Guid userId, int exerciseId, CancellationToken cancellationToken) =>
        db.Exercises.AnyAsync(item => item.Id == exerciseId && (item.UserId == null || item.UserId == userId), cancellationToken);

    public async Task<IReadOnlyList<ExerciseHistoryResponse>> ListExerciseHistoryAsync(
        Guid userId, int exerciseId, CancellationToken cancellationToken) =>
        await db.WorkoutExecutionSets.AsNoTracking()
            .Where(item => item.WorkoutExecutionExercise.ExerciseId == exerciseId
                && item.WorkoutExecutionExercise.WorkoutExecution.Status == WorkoutExecutionStatus.Completed
                && item.WorkoutExecutionExercise.WorkoutExecution.Workout.WorkoutGroup.UserId == userId)
            .OrderByDescending(item => item.RecordedAt).ThenByDescending(item => item.Id)
            .Select(item => new ExerciseHistoryResponse(
                item.WorkoutExecutionExercise.WorkoutExecutionId, item.Number, item.Load,
                item.Repetitions, item.RecordedAt, item.Observation))
            .ToListAsync(cancellationToken);

    public async Task SaveAsync(CancellationToken cancellationToken) =>
        await db.SaveChangesAsync(cancellationToken);

    private Task<WorkoutExecution?> FindTrackedAsync(
        Guid userId, int executionId, CancellationToken cancellationToken) =>
        QueryExecution(userId, executionId, tracking: true).SingleOrDefaultAsync(cancellationToken);

    private IQueryable<WorkoutExecution> QueryExecution(Guid userId, int? executionId, bool tracking)
    {
        var query = db.WorkoutExecutions
            .Where(execution => execution.Workout.WorkoutGroup.UserId == userId);
        if (executionId is not null)
            query = query.Where(execution => execution.Id == executionId);
        if (!tracking)
            query = query.AsNoTracking();
        return query
            .Include(execution => execution.Workout)
                .ThenInclude(workout => workout.WorkoutGroup)
            .Include(execution => execution.Exercises)
                .ThenInclude(exercise => exercise.Sets);
    }
}
