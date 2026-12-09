using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Application.Features.Cardio;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Infrastructure.Persistence;

public sealed class CardioRepository(WorkoutTrackerDbContext db) : ICardioRepository
{
    private IQueryable<Exercise> AvailableExercises(Guid userId) =>
        db.Exercises.Where(exercise => (exercise.UserId == null || exercise.UserId == userId)
            && exercise.IsActive && exercise.MuscleGroup.IsActive
            && exercise.MuscleGroup.UserId == null && exercise.MuscleGroup.Name == "Cardio");

    public async Task<IReadOnlyList<CardioExerciseResponse>> ListExercisesAsync(Guid userId, CancellationToken cancellationToken) =>
        await AvailableExercises(userId).AsNoTracking().OrderBy(exercise => exercise.Name)
            .Select(exercise => new CardioExerciseResponse(exercise.Id, exercise.Name, exercise.ImageReference))
            .ToListAsync(cancellationToken);

    public Task<Exercise?> FindExerciseAsync(Guid userId, int id, CancellationToken cancellationToken) =>
        AvailableExercises(userId).AsNoTracking().SingleOrDefaultAsync(exercise => exercise.Id == id, cancellationToken);

    public Task<CardioExecution?> GetAsync(Guid userId, int id, CancellationToken cancellationToken) =>
        db.CardioExecutions.AsNoTracking().SingleOrDefaultAsync(execution => execution.UserId == userId && execution.Id == id, cancellationToken);

    public Task<CardioExecution?> GetActiveAsync(Guid userId, CancellationToken cancellationToken) =>
        db.CardioExecutions.AsNoTracking().SingleOrDefaultAsync(execution => execution.UserId == userId && execution.FinishedAt == null, cancellationToken);

    public async Task<T> WithUserLockAsync<T>(Guid userId, Func<Task<T>> action, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {userId} FOR UPDATE")
            .AsNoTracking().SingleAsync(cancellationToken);
        var result = await action();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<T> WithExecutionLockAsync<T>(Guid userId, int id, Func<CardioExecution?, Task<T>> action, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var execution = await db.CardioExecutions
            .FromSqlInterpolated($"SELECT * FROM \"CardioExecutions\" WHERE \"UserId\" = {userId} AND \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        var result = await action(execution);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public void Add(CardioExecution execution) => db.CardioExecutions.Add(execution);
    public void Remove(CardioExecution execution) => db.CardioExecutions.Remove(execution);
    public async Task SaveAsync(CancellationToken cancellationToken) => await db.SaveChangesAsync(cancellationToken);
}
