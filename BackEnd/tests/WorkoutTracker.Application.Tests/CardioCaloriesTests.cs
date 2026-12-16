using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.BodyMeasurements;
using WorkoutTracker.Application.Features.Cardio;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Tests;

public sealed class CardioCaloriesTests
{
    private static readonly Guid User = Guid.NewGuid();

    [Fact]
    public async Task Manual_EstimatesWithWeightOfAuthenticatedUserOnFinishDate()
    {
        var measurements = new Measurements { Weight = 80 };
        var service = new CardioService(new Repository(), measurements, new CurrentUser(), new Clock());

        var result = await service.ManualAsync(1, 1800, null, null, CancellationToken.None);

        Assert.Equal(280, result.Execution!.EstimatedCalories);
        Assert.Equal((User, new DateOnly(2026, 12, 15)), measurements.Requested);
        measurements.Weight = null;
        Assert.Null((await service.ManualAsync(1, 1800, null, null, CancellationToken.None)).Execution!.EstimatedCalories);
    }

    private sealed class Measurements : IBodyMeasurementRepository
    {
        public decimal? Weight { get; set; }
        public (Guid, DateOnly) Requested { get; private set; }
        public Task<decimal?> FindWeightAsync(Guid userId, DateOnly date, CancellationToken cancellationToken)
        {
            Requested = (userId, date);
            return Task.FromResult(Weight);
        }
        public Task<IReadOnlyList<BodyMeasurement>> ListAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<BodyMeasurement?> FindAsync(Guid userId, int id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Add(BodyMeasurement measurement) => throw new NotSupportedException();
        public Task<bool> TrySaveAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class Repository : ICardioRepository
    {
        public Task<Exercise?> FindExerciseAsync(Guid userId, int id, CancellationToken cancellationToken) =>
            Task.FromResult<Exercise?>(Exercise.Create(userId, 1, "Bicicleta", null));
        public void Add(CardioExecution execution) { }
        public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IReadOnlyList<CardioExerciseResponse>> ListExercisesAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<CardioExecution?> GetAsync(Guid userId, int id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<CardioExecution?> GetActiveAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<T> WithUserLockAsync<T>(Guid userId, Func<Task<T>> action, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<T> WithExecutionLockAsync<T>(Guid userId, int id, Func<CardioExecution?, Task<T>> action, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Remove(CardioExecution execution) => throw new NotSupportedException();
    }

    private sealed class Clock : IClock { public DateTimeOffset UtcNow => new(2026, 12, 15, 8, 0, 0, TimeSpan.Zero); }
    private sealed class CurrentUser : ICurrentUser
    {
        public Guid? UserId => User;
        public Guid? SessionId => null;
    }
}
