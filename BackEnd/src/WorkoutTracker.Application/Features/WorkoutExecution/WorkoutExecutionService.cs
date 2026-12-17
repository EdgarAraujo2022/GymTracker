using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.BodyMeasurements;
using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Domain.Services;
using WorkoutExecutionEntity = WorkoutTracker.Domain.Entities.WorkoutExecution;

namespace WorkoutTracker.Application.Features.WorkoutExecution;

/// <summary>Registro de uma série realizada durante uma execução.</summary>
public sealed record WorkoutExecutionSetResponse(
    int Number,
    decimal Load,
    int Repetitions,
    DateTimeOffset RecordedAt,
    string? Observation);

/// <summary>Exercício planejado e resultados registrados na execução.</summary>
public sealed record WorkoutExecutionExerciseResponse(
    int Id,
    int ExerciseId,
    string ExerciseName,
    string? ExerciseDescription,
    string? ImageReference,
    int Order,
    int PlannedSets,
    string PlannedRepetitions,
    int PlannedRestSeconds,
    string? PlannedObservation,
    decimal? PlannedWeight,
    IReadOnlyList<WorkoutExecutionSetResponse> Sets);

/// <summary>Execução de treino e cópia das configurações utilizadas ao iniciá-la.</summary>
public sealed record WorkoutExecutionResponse(
    int Id,
    int WorkoutId,
    string WorkoutName,
    string WorkoutGroupName,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    string Status,
    IReadOnlyList<WorkoutExecutionExerciseResponse> Exercises,
    int? EstimatedCalories);

/// <summary>Série de uma execução concluída, preservada no histórico do exercício.</summary>
public sealed record ExerciseHistoryResponse(
    int ExecutionId, int Number, decimal Load, int Repetitions, DateTimeOffset RecordedAt, string? Observation);

public sealed record ActiveExecutionResult(bool WorkoutFound, WorkoutExecutionResponse? Execution);

public enum StartExecutionStatus { Started, NotFound, InactiveWorkout, EmptyWorkout, AlreadyInProgress }
public sealed record StartExecutionResult(StartExecutionStatus Status, WorkoutExecutionResponse? Execution);
public enum ExecutionMutationStatus { Updated, NotFound, Completed }
public enum ExecutionDeletionStatus { Deleted, NotFound, InProgress }
public sealed record ExecutionMutationResult(ExecutionMutationStatus Status, WorkoutExecutionResponse? Execution);

public interface IWorkoutExecutionUseCases
{
    Task<StartExecutionResult> StartAsync(int workoutId, CancellationToken cancellationToken);
    Task<WorkoutExecutionResponse?> GetAsync(int id, CancellationToken cancellationToken);
    Task<ActiveExecutionResult> GetActiveAsync(int workoutId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ExerciseHistoryResponse>?> GetExerciseHistoryAsync(int exerciseId, CancellationToken cancellationToken);
    Task<ExecutionMutationResult> RecordSetAsync(
        int executionId,
        int executionExerciseId,
        int number,
        decimal load,
        int repetitions,
        string? observation,
        CancellationToken cancellationToken);
    Task<ExecutionMutationResult> RemoveSetAsync(
        int executionId, int executionExerciseId, int number, CancellationToken cancellationToken);
    Task<ExecutionMutationResult> FinishAsync(int executionId, CancellationToken cancellationToken);
    Task<ExecutionDeletionStatus> DeleteAsync(int executionId, CancellationToken cancellationToken);
}

public sealed class WorkoutExecutionService(
    IWorkoutExecutionRepository repository,
    IBodyMeasurementRepository measurements,
    ICurrentUser currentUser,
    IClock clock) : IWorkoutExecutionUseCases
{
    private Guid UserId => currentUser.UserId is { } id && id != Guid.Empty
        ? id : throw new InvalidOperationException("Usuário autenticado inválido.");

    public Task<StartExecutionResult> StartAsync(int workoutId, CancellationToken cancellationToken)
    {
        var userId = UserId;
        return repository.WithWorkoutLockAsync(userId, workoutId, async workout =>
        {
            if (workout is null) return new(StartExecutionStatus.NotFound, null);
            if (!workout.IsActive || !workout.WorkoutGroup.IsActive)
                return new(StartExecutionStatus.InactiveWorkout, null);
            if (!workout.Exercises.Any(item => !item.IsRemoved))
                return new(StartExecutionStatus.EmptyWorkout, null);
            if (await repository.FindInProgressAsync(userId, workoutId, cancellationToken) is not null)
                return new(StartExecutionStatus.AlreadyInProgress, null);

            var execution = WorkoutExecutionEntity.Start(workout, clock.UtcNow);
            repository.Add(execution);
            await repository.SaveAsync(cancellationToken);
            return new StartExecutionResult(StartExecutionStatus.Started, Map(execution));
        }, cancellationToken);
    }

    public async Task<WorkoutExecutionResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var execution = await repository.FindAsync(UserId, id, cancellationToken);
        return execution is null ? null : await MapAsync(execution, cancellationToken);
    }

    public async Task<ActiveExecutionResult> GetActiveAsync(int workoutId, CancellationToken cancellationToken)
    {
        var userId = UserId;
        if (!await repository.OwnsWorkoutAsync(userId, workoutId, cancellationToken))
            return new(false, null);
        var execution = await repository.FindInProgressAsync(userId, workoutId, cancellationToken);
        return new(true, execution is null ? null : Map(execution));
    }

    public async Task<IReadOnlyList<ExerciseHistoryResponse>?> GetExerciseHistoryAsync(
        int exerciseId, CancellationToken cancellationToken)
    {
        var userId = UserId;
        if (!await repository.OwnsExerciseAsync(userId, exerciseId, cancellationToken))
            return null;
        return await repository.ListExerciseHistoryAsync(userId, exerciseId, cancellationToken);
    }

    public Task<ExecutionMutationResult> RecordSetAsync(
        int executionId,
        int executionExerciseId,
        int number,
        decimal load,
        int repetitions,
        string? observation,
        CancellationToken cancellationToken)
    {
        var userId = UserId;
        return repository.WithExecutionLockAsync(userId, executionId, async execution =>
        {
            if (execution is null) return new(ExecutionMutationStatus.NotFound, null);
            if (execution.Status != WorkoutExecutionStatus.InProgress)
                return new(ExecutionMutationStatus.Completed, await MapAsync(execution, cancellationToken));
            if (!execution.Exercises.Any(item => item.Id == executionExerciseId))
                return new(ExecutionMutationStatus.NotFound, null);

            execution.RecordSet(executionExerciseId, number, load, repetitions, observation, clock.UtcNow);
            await repository.SaveAsync(cancellationToken);
            return new ExecutionMutationResult(ExecutionMutationStatus.Updated, Map(execution));
        }, cancellationToken);
    }

    public Task<ExecutionMutationResult> RemoveSetAsync(
        int executionId, int executionExerciseId, int number, CancellationToken cancellationToken)
    {
        var userId = UserId;
        return repository.WithExecutionLockAsync(userId, executionId, async execution =>
        {
            if (execution is null) return new(ExecutionMutationStatus.NotFound, null);
            if (execution.Status != WorkoutExecutionStatus.InProgress)
                return new(ExecutionMutationStatus.Completed, await MapAsync(execution, cancellationToken));
            if (!execution.RemoveSet(executionExerciseId, number))
                return new(ExecutionMutationStatus.NotFound, null);

            await repository.SaveAsync(cancellationToken);
            return new ExecutionMutationResult(ExecutionMutationStatus.Updated, Map(execution));
        }, cancellationToken);
    }

    public Task<ExecutionMutationResult> FinishAsync(int executionId, CancellationToken cancellationToken)
    {
        var userId = UserId;
        return repository.WithExecutionLockAsync(userId, executionId, async execution =>
        {
            if (execution is null) return new(ExecutionMutationStatus.NotFound, null);
            if (execution.Status != WorkoutExecutionStatus.InProgress)
                return new(ExecutionMutationStatus.Completed, await MapAsync(execution, cancellationToken));

            execution.Finish(clock.UtcNow);
            await repository.SaveAsync(cancellationToken);
            return new ExecutionMutationResult(ExecutionMutationStatus.Updated, await MapAsync(execution, cancellationToken));
        }, cancellationToken);
    }

    /// <summary>Exclui definitivamente uma execução concluída e suas séries.</summary>
    public Task<ExecutionDeletionStatus> DeleteAsync(int executionId, CancellationToken cancellationToken) =>
        repository.WithExecutionLockAsync(UserId, executionId, async execution =>
        {
            if (execution is null) return ExecutionDeletionStatus.NotFound;
            if (execution.Status != WorkoutExecutionStatus.Completed) return ExecutionDeletionStatus.InProgress;
            repository.Remove(execution);
            await repository.SaveAsync(cancellationToken);
            return ExecutionDeletionStatus.Deleted;
        }, cancellationToken);

    /// <summary>Inclui a estimativa de calorias, disponível somente em execuções concluídas.</summary>
    private async Task<WorkoutExecutionResponse> MapAsync(WorkoutExecutionEntity execution, CancellationToken cancellationToken)
    {
        if (execution.FinishedAt is not { } finishedAt) return Map(execution);
        var weight = await measurements.FindWeightAsync(UserId, DateOnly.FromDateTime(finishedAt.UtcDateTime), cancellationToken);
        return Map(execution, CalorieEstimator.ForWorkout(execution, weight));
    }

    private static WorkoutExecutionResponse Map(WorkoutExecutionEntity execution, int? estimatedCalories = null) =>
        new(
            execution.Id,
            execution.WorkoutId,
            execution.WorkoutNameSnapshot,
            execution.WorkoutGroupNameSnapshot,
            execution.StartedAt,
            execution.FinishedAt,
            execution.Status == WorkoutExecutionStatus.InProgress ? "InProgress" : "Completed",
            execution.Exercises.OrderBy(item => item.Order)
                .Select(item => new WorkoutExecutionExerciseResponse(
                    item.Id,
                    item.ExerciseId,
                    item.ExerciseNameSnapshot,
                    item.ExerciseDescriptionSnapshot,
                    item.ImageReferenceSnapshot,
                    item.Order,
                    item.PlannedSets,
                    item.PlannedRepetitions,
                    item.PlannedRestSeconds,
                    item.PlannedObservation,
                    item.PlannedWeight,
                    item.Sets.OrderBy(set => set.Number)
                        .Select(set => new WorkoutExecutionSetResponse(
                            set.Number, set.Load, set.Repetitions, set.RecordedAt, set.Observation))
                        .ToList()))
                .ToList(),
            estimatedCalories);
}
