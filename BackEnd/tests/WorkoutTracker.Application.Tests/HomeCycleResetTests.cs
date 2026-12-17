using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Home;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Tests;

public sealed class HomeCycleResetTests
{
    private static readonly Guid User = Guid.NewGuid();

    [Theory]
    [InlineData(1, false, CycleResetStatus.Reset)]
    [InlineData(0, false, CycleResetStatus.NothingCompleted)]
    [InlineData(1, true, CycleResetStatus.InProgress)]
    public async Task Reset_RequiresOneCompletedWorkoutAndNoActiveExecution(
        int completed, bool active, CycleResetStatus expected)
    {
        var repository = new Repository(completed, active);
        var service = new HomeService(repository, new CurrentUser());

        var home = await service.GetAsync(12, 2026, CancellationToken.None);

        Assert.Equal(expected == CycleResetStatus.Reset, home.CanResetCycle);
        Assert.Equal(expected, await service.ResetCycleAsync(1, CancellationToken.None));
        Assert.Equal(1, repository.Group.CurrentCycleNumber);
        Assert.Equal(expected == CycleResetStatus.Reset, repository.Detached);
    }

    [Fact]
    public async Task Reset_ReturnsToFirstCycleEvenWithoutCompletions()
    {
        var repository = new Repository(0, false);
        repository.Group.AdvanceCycle();
        var service = new HomeService(repository, new CurrentUser());

        Assert.True((await service.GetAsync(12, 2026, CancellationToken.None)).CanResetCycle);
        Assert.Equal(CycleResetStatus.Reset, await service.ResetCycleAsync(1, CancellationToken.None));
        Assert.Equal(1, repository.Group.CurrentCycleNumber);
        Assert.True(repository.Detached);
    }

    [Theory]
    [InlineData(1, CycleResetStatus.Incomplete, 1)]
    [InlineData(2, CycleResetStatus.Advanced, 2)]
    public async Task Advance_RequiresAllWorkoutsCompleted(int completed, CycleResetStatus expected, int cycle)
    {
        var repository = new Repository(completed, false);
        var service = new HomeService(repository, new CurrentUser());

        Assert.Equal(completed == 2, (await service.GetAsync(12, 2026, CancellationToken.None)).CanAdvanceCycle);
        Assert.Equal(expected, await service.AdvanceCycleAsync(1, CancellationToken.None));
        Assert.Equal(cycle, repository.Group.CurrentCycleNumber);
        Assert.False(repository.Detached);
    }

    private sealed class Repository(int completed, bool active) : IHomeRepository
    {
        public WorkoutGroup Group { get; } = WorkoutGroup.Create(User, "Rotina", null);
        public Task<WorkoutGroup?> GetCurrentGroupAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<WorkoutGroup?>(Group);
        public Task<IReadOnlyList<HomeWorkoutData>> ListActiveWorkoutsAsync(int workoutGroupId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<HomeWorkoutData>>([new(1, "A", null, 1, 1), new(2, "B", null, 2, 1)]);
        public Task<IReadOnlyList<HomeCycleExecutionData>> ListCycleCompletionsAsync(
            Guid userId, int workoutGroupId, int cycleNumber, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<HomeCycleExecutionData>>(Enumerable.Range(1, completed)
                .Select(id => new HomeCycleExecutionData(id, id, WorkoutExecutionStatus.Completed, DateTimeOffset.UnixEpoch)).ToList());
        public Task<IReadOnlyList<HomeCalendarData>> ListCalendarAsync(
            Guid userId, DateTimeOffset fromInclusive, DateTimeOffset toExclusive, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<HomeCalendarData>>([]);
        public Task<T> WithGroupLockAsync<T>(
            Guid userId, int workoutGroupId, Func<WorkoutGroup?, Task<T>> action, CancellationToken cancellationToken) => action(Group);
        public Task<bool> HasActiveExecutionAsync(int workoutGroupId, CancellationToken cancellationToken) => Task.FromResult(active);
        public bool Detached { get; private set; }
        public Task DetachExecutionsFromCyclesAsync(int workoutGroupId, CancellationToken cancellationToken)
        {
            Detached = true;
            return Task.CompletedTask;
        }
        public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class CurrentUser : ICurrentUser
    {
        public Guid? UserId => User;
        public Guid? SessionId => null;
    }
}
