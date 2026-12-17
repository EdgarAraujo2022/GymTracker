using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.BodyMeasurements;
using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Domain.Services;

namespace WorkoutTracker.Application.Features.Cardio;

/// <summary>Exercício de cardio disponível para iniciar ou registrar.</summary>
public sealed record CardioExerciseResponse(int Id, string Name, string? ImageReference);

/// <summary>Execução independente de cardio, em andamento ou concluída.</summary>
public sealed record CardioResponse(
    int Id, int ExerciseId, string ExerciseName, string? ImageReference,
    DateTimeOffset StartedAt, DateTimeOffset? RunningSince, DateTimeOffset? FinishedAt,
    long ElapsedTicks, DateTimeOffset ServerNow, decimal? DistanceKm, string? Observation, int? EstimatedCalories);

public enum CardioStatus { Success, NotFound, AlreadyActive, InvalidState }
public sealed record CardioResult(CardioStatus Status, CardioResponse? Execution);

public interface ICardioRepository
{
    Task<IReadOnlyList<CardioExerciseResponse>> ListExercisesAsync(Guid userId, CancellationToken cancellationToken);
    Task<Exercise?> FindExerciseAsync(Guid userId, int id, CancellationToken cancellationToken);
    Task<CardioExecution?> GetAsync(Guid userId, int id, CancellationToken cancellationToken);
    Task<CardioExecution?> GetActiveAsync(Guid userId, CancellationToken cancellationToken);
    Task<T> WithUserLockAsync<T>(Guid userId, Func<Task<T>> action, CancellationToken cancellationToken);
    Task<T> WithExecutionLockAsync<T>(Guid userId, int id, Func<CardioExecution?, Task<T>> action, CancellationToken cancellationToken);
    void Add(CardioExecution execution);
    void Remove(CardioExecution execution);
    Task SaveAsync(CancellationToken cancellationToken);
}

public interface ICardioUseCases
{
    Task<IReadOnlyList<CardioExerciseResponse>> ExercisesAsync(CancellationToken cancellationToken);
    Task<CardioResponse?> GetAsync(int id, CancellationToken cancellationToken);
    Task<CardioResponse?> ActiveAsync(CancellationToken cancellationToken);
    Task<CardioResult> StartAsync(int exerciseId, CancellationToken cancellationToken);
    Task<CardioResult> ManualAsync(int exerciseId, int seconds, decimal? distanceKm, string? observation, CancellationToken cancellationToken);
    Task<CardioResult> PauseAsync(int id, CancellationToken cancellationToken);
    Task<CardioResult> ResumeAsync(int id, CancellationToken cancellationToken);
    Task<CardioResult> FinishAsync(int id, decimal? distanceKm, string? observation, CancellationToken cancellationToken);
    Task<CardioStatus> DiscardAsync(int id, CancellationToken cancellationToken);
    Task<CardioStatus> DeleteCompletedAsync(int id, CancellationToken cancellationToken);
}

public sealed class CardioService(ICardioRepository repository, IBodyMeasurementRepository measurements, ICurrentUser currentUser, IClock clock) : ICardioUseCases
{
    private Guid UserId => currentUser.UserId is { } id && id != Guid.Empty
        ? id : throw new InvalidOperationException("Usuário autenticado inválido.");

    public Task<IReadOnlyList<CardioExerciseResponse>> ExercisesAsync(CancellationToken cancellationToken) =>
        repository.ListExercisesAsync(UserId, cancellationToken);

    public async Task<CardioResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var execution = await repository.GetAsync(UserId, id, cancellationToken);
        return execution is null ? null : await MapAsync(execution, cancellationToken);
    }

    public async Task<CardioResponse?> ActiveAsync(CancellationToken cancellationToken)
    {
        var execution = await repository.GetActiveAsync(UserId, cancellationToken);
        return execution is null ? null : await MapAsync(execution, cancellationToken);
    }

    public Task<CardioResult> StartAsync(int exerciseId, CancellationToken cancellationToken)
    {
        var userId = UserId;
        return repository.WithUserLockAsync<CardioResult>(userId, async () =>
        {
            if (await repository.GetActiveAsync(userId, cancellationToken) is not null)
                return new(CardioStatus.AlreadyActive, null);
            var exercise = await repository.FindExerciseAsync(userId, exerciseId, cancellationToken);
            if (exercise is null) return new(CardioStatus.NotFound, null);
            var execution = CardioExecution.Start(userId, exercise, clock.UtcNow);
            repository.Add(execution);
            await repository.SaveAsync(cancellationToken);
            return new(CardioStatus.Success, await MapAsync(execution, cancellationToken));
        }, cancellationToken);
    }

    public async Task<CardioResult> ManualAsync(int exerciseId, int seconds, decimal? distanceKm, string? observation, CancellationToken cancellationToken)
    {
        var userId = UserId;
        var exercise = await repository.FindExerciseAsync(userId, exerciseId, cancellationToken);
        if (exercise is null) return new(CardioStatus.NotFound, null);
        var execution = CardioExecution.Manual(userId, exercise, clock.UtcNow, seconds, distanceKm, observation);
        repository.Add(execution);
        await repository.SaveAsync(cancellationToken);
        return new(CardioStatus.Success, await MapAsync(execution, cancellationToken));
    }

    public Task<CardioResult> PauseAsync(int id, CancellationToken cancellationToken) =>
        MutateAsync(id, execution => execution.RunningSince is not null, execution => execution.Pause(clock.UtcNow), cancellationToken);

    public Task<CardioResult> ResumeAsync(int id, CancellationToken cancellationToken) =>
        MutateAsync(id, execution => execution.RunningSince is null, execution => execution.Resume(clock.UtcNow), cancellationToken);

    public Task<CardioResult> FinishAsync(int id, decimal? distanceKm, string? observation, CancellationToken cancellationToken) =>
        MutateAsync(id, execution => execution.ElapsedTicks > 0 || (execution.RunningSince is { } since && clock.UtcNow > since),
            execution => execution.Complete(clock.UtcNow, distanceKm, observation), cancellationToken);

    public Task<CardioStatus> DiscardAsync(int id, CancellationToken cancellationToken) =>
        RemoveAsync(id, completed: false, cancellationToken);

    /// <summary>Exclui definitivamente uma atividade concluída do histórico.</summary>
    public Task<CardioStatus> DeleteCompletedAsync(int id, CancellationToken cancellationToken) =>
        RemoveAsync(id, completed: true, cancellationToken);

    private Task<CardioStatus> RemoveAsync(int id, bool completed, CancellationToken cancellationToken) =>
        repository.WithExecutionLockAsync(UserId, id, async execution =>
        {
            if (execution is null) return CardioStatus.NotFound;
            if (execution.FinishedAt is not null != completed) return CardioStatus.InvalidState;
            repository.Remove(execution);
            await repository.SaveAsync(cancellationToken);
            return CardioStatus.Success;
        }, cancellationToken);

    private Task<CardioResult> MutateAsync(int id, Func<CardioExecution, bool> valid, Action<CardioExecution> action, CancellationToken cancellationToken)
    {
        var userId = UserId;
        return repository.WithExecutionLockAsync<CardioResult>(userId, id, async execution =>
        {
            if (execution is null) return new(CardioStatus.NotFound, null);
            if (execution.FinishedAt is not null || !valid(execution)) return new(CardioStatus.InvalidState, null);
            action(execution);
            await repository.SaveAsync(cancellationToken);
            return new(CardioStatus.Success, await MapAsync(execution, cancellationToken));
        }, cancellationToken);
    }

    /// <summary>Inclui a estimativa de calorias, disponível somente em atividades concluídas.</summary>
    private async Task<CardioResponse> MapAsync(CardioExecution execution, CancellationToken cancellationToken)
    {
        var weight = execution.FinishedAt is { } finishedAt
            ? await measurements.FindWeightAsync(execution.UserId, DateOnly.FromDateTime(finishedAt.UtcDateTime), cancellationToken)
            : null;
        return Map(execution, CalorieEstimator.ForCardio(execution, weight));
    }

    private CardioResponse Map(CardioExecution execution, int? estimatedCalories) => new(
        execution.Id, execution.ExerciseId, execution.ExerciseName, execution.ImageReference,
        execution.StartedAt, execution.RunningSince, execution.FinishedAt, execution.ElapsedTicks,
        clock.UtcNow, execution.DistanceKm, execution.Observation, estimatedCalories);
}
