using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Features.Home;

/// <summary>Treino apresentado no quadro de sequência da Home.</summary>
public sealed record HomeWorkoutItem(
    int Id,
    string Name,
    string? Description,
    int Order,
    int ExerciseCount,
    bool IsCompleted,
    DateTimeOffset? LatestCompletion,
    bool IsInProgress,
    int? ActiveExecutionId);

/// <summary>Execução concluída apresentada no calendário mensal.</summary>
public sealed record HomeCalendarItem(
    int ExecutionId,
    string WorkoutName,
    DateTimeOffset CompletedAt,
    string Type = "Workout");

/// <summary>Grupo atualmente selecionado e o ciclo de execução vigente.</summary>
public sealed record CurrentWorkoutGroupResponse(
    int Id,
    string Name,
    string? Description,
    int WorkoutCount,
    int CycleNumber);

public sealed record HomeWorkoutData(
    int Id,
    string Name,
    string? Description,
    int Order,
    int ExerciseCount);

public sealed record HomeCycleExecutionData(
    int Id,
    int WorkoutId,
    WorkoutExecutionStatus Status,
    DateTimeOffset? FinishedAt);

public sealed record HomeCalendarData(
    int Id,
    string WorkoutName,
    DateTimeOffset CompletedAt,
    string Type = "Workout");

/// <summary>Resumo da rotina atual e das atividades finalizadas no mês solicitado.</summary>
public sealed record HomeResponse(
    CurrentWorkoutGroupResponse? CurrentWorkoutGroup,
    IReadOnlyList<HomeWorkoutItem> WorkoutSequence,
    IReadOnlyList<HomeCalendarItem> Calendar,
    bool CanResetCycle,
    bool CanAdvanceCycle);

public enum CycleResetStatus { Reset, NotFound, Inactive, InProgress, NothingCompleted, Incomplete, Advanced }

public interface IHomeRepository
{
    Task<WorkoutGroup?> GetCurrentGroupAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<HomeWorkoutData>> ListActiveWorkoutsAsync(int workoutGroupId, CancellationToken cancellationToken);
    Task<IReadOnlyList<HomeCycleExecutionData>> ListCycleCompletionsAsync(
        Guid userId, int workoutGroupId, int cycleNumber, CancellationToken cancellationToken);
    Task<IReadOnlyList<HomeCalendarData>> ListCalendarAsync(
        Guid userId, DateTimeOffset fromInclusive, DateTimeOffset toExclusive, CancellationToken cancellationToken);
    Task<T> WithGroupLockAsync<T>(
        Guid userId, int workoutGroupId, Func<WorkoutGroup?, Task<T>> action, CancellationToken cancellationToken);
    Task<bool> HasActiveExecutionAsync(int workoutGroupId, CancellationToken cancellationToken);
    /// <summary>Retira as execuções do grupo da contagem de ciclos, preservando o histórico.</summary>
    Task DetachExecutionsFromCyclesAsync(int workoutGroupId, CancellationToken cancellationToken);
    Task SaveAsync(CancellationToken cancellationToken);
}

public interface IHomeUseCases
{
    Task<HomeResponse> GetAsync(int month, int year, CancellationToken cancellationToken);
    Task<CycleResetStatus> ResetCycleAsync(int workoutGroupId, CancellationToken cancellationToken);
    Task<CycleResetStatus> AdvanceCycleAsync(int workoutGroupId, CancellationToken cancellationToken);
}

public sealed class HomeService(
    IHomeRepository repository,
    ICurrentUser currentUser) : IHomeUseCases
{
    private Guid UserId => currentUser.UserId is { } id && id != Guid.Empty
        ? id : throw new InvalidOperationException("Usuário autenticado inválido.");

    public async Task<HomeResponse> GetAsync(int month, int year, CancellationToken cancellationToken)
    {
        var firstDay = new DateTimeOffset(year, month, 1, 0, 0, 0, TimeSpan.Zero);
        var nextMonth = firstDay.AddMonths(1);
        var group = await repository.GetCurrentGroupAsync(UserId, cancellationToken);
        IReadOnlyList<HomeWorkoutData> workouts = [];
        IReadOnlyList<HomeCycleExecutionData> completions = [];
        var hasActiveExecution = false;
        if (group is not null)
        {
            workouts = await repository.ListActiveWorkoutsAsync(group.Id, cancellationToken);
            completions = await repository.ListCycleCompletionsAsync(
                UserId, group.Id, group.CurrentCycleNumber, cancellationToken);
            hasActiveExecution = await repository.HasActiveExecutionAsync(group.Id, cancellationToken);
        }

        var latestByWorkout = completions
            .Where(item => item.Status == WorkoutExecutionStatus.Completed && item.FinishedAt is not null)
            .GroupBy(item => item.WorkoutId)
            .ToDictionary(grouping => grouping.Key, grouping => grouping.Max(item => item.FinishedAt));
        var activeByWorkout = completions
            .Where(item => item.Status == WorkoutExecutionStatus.InProgress)
            .ToDictionary(item => item.WorkoutId, item => item.Id);
        var cards = workouts.OrderBy(item => item.Order).ThenBy(item => item.Id)
            .Select(workout =>
            {
                var isInProgress = activeByWorkout.TryGetValue(workout.Id, out var activeExecutionId);
                var isCompleted = latestByWorkout.TryGetValue(workout.Id, out var finishedAt);
                return new HomeWorkoutItem(
                    workout.Id,
                    workout.Name,
                    workout.Description,
                    workout.Order,
                    workout.ExerciseCount,
                    isCompleted,
                    finishedAt,
                    isInProgress,
                    isInProgress ? activeExecutionId : null);
            })
            .ToList();

        var mostRecentlyCompletedIndex = cards.Select((item, index) => (item, index))
            .Where(pair => pair.item.LatestCompletion is not null)
            .OrderByDescending(pair => pair.item.LatestCompletion)
            .Select(pair => (int?)pair.index)
            .FirstOrDefault();
        var allComplete = cards.Count > 0 && cards.All(item => item.IsCompleted);
        var startIndex = mostRecentlyCompletedIndex is null
            ? 0
            : Math.Max(0, mostRecentlyCompletedIndex.Value - 2);
        if (allComplete)
            startIndex = Math.Max(0, cards.Count - 5);
        var sequence = cards.Skip(startIndex).Take(5).ToList();

        var calendarRecords = await repository.ListCalendarAsync(UserId, firstDay, nextMonth, cancellationToken);
        var calendar = calendarRecords
            .Select(item => new HomeCalendarItem(item.Id, item.WorkoutName, item.CompletedAt, item.Type))
            .ToList();
        var groupResponse = group is null
            ? null
            : new CurrentWorkoutGroupResponse(
                group.Id, group.Name, group.Description, workouts.Count, group.CurrentCycleNumber);
        var canResetCycle = !hasActiveExecution
            && (group?.CurrentCycleNumber > 1 || cards.Any(item => item.IsCompleted));
        return new HomeResponse(groupResponse, sequence, calendar, canResetCycle, allComplete && !hasActiveExecution);
    }

    public Task<CycleResetStatus> ResetCycleAsync(int workoutGroupId, CancellationToken cancellationToken) =>
        ChangeCycleAsync(workoutGroupId, async (group, workouts, completedIds) =>
        {
            if (group.CurrentCycleNumber == 1 && !workouts.Any(item => completedIds.Contains(item.Id)))
                return CycleResetStatus.NothingCompleted;
            await repository.DetachExecutionsFromCyclesAsync(group.Id, cancellationToken);
            group.ResetCycle();
            return CycleResetStatus.Reset;
        }, cancellationToken);

    public Task<CycleResetStatus> AdvanceCycleAsync(int workoutGroupId, CancellationToken cancellationToken) =>
        ChangeCycleAsync(workoutGroupId, (group, workouts, completedIds) =>
        {
            if (workouts.Count == 0 || workouts.Any(item => !completedIds.Contains(item.Id)))
                return Task.FromResult(CycleResetStatus.Incomplete);
            group.AdvanceCycle();
            return Task.FromResult(CycleResetStatus.Advanced);
        }, cancellationToken);

    private Task<CycleResetStatus> ChangeCycleAsync(
        int workoutGroupId,
        Func<WorkoutGroup, IReadOnlyList<HomeWorkoutData>, HashSet<int>, Task<CycleResetStatus>> change,
        CancellationToken cancellationToken)
    {
        var userId = UserId;
        return repository.WithGroupLockAsync(userId, workoutGroupId, async group =>
        {
            if (group is null) return CycleResetStatus.NotFound;
            if (!group.IsActive) return CycleResetStatus.Inactive;
            if (await repository.HasActiveExecutionAsync(group.Id, cancellationToken))
                return CycleResetStatus.InProgress;

            var workouts = await repository.ListActiveWorkoutsAsync(group.Id, cancellationToken);
            var executions = await repository.ListCycleCompletionsAsync(
                userId, group.Id, group.CurrentCycleNumber, cancellationToken);
            var completedIds = executions
                .Where(item => item.Status == WorkoutExecutionStatus.Completed)
                .Select(item => item.WorkoutId)
                .ToHashSet();
            var status = await change(group, workouts, completedIds);
            await repository.SaveAsync(cancellationToken);
            return status;
        }, cancellationToken);
    }
}
