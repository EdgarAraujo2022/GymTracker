using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.BodyMeasurements;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Application.Tests;

public sealed class BodyMeasurementServiceTests
{
    private static readonly BodyMeasurementValues Weight = new(80, null, null, null, null, null, null, null);
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 15);
    private readonly Repository repository = new();
    private readonly Guid user = Guid.NewGuid();

    [Fact]
    public async Task Create_UsesAuthenticatedOwnerAndIsolatesUsers()
    {
        var created = await Service(user).CreateAsync(Today, Weight, CancellationToken.None);
        var other = Service(Guid.NewGuid());

        Assert.Equal(BodyMeasurementStatus.Success, created.Status);
        Assert.Equal(user, Assert.Single(repository.Items).UserId);
        Assert.Single(await Service(user).ListAsync(CancellationToken.None));
        Assert.Empty(await other.ListAsync(CancellationToken.None));
        Assert.Null(await other.GetAsync(created.Measurement!.Id, CancellationToken.None));
        Assert.Equal(BodyMeasurementStatus.NotFound,
            (await other.UpdateAsync(created.Measurement.Id, Today, Weight with { WeightKg = 1 }, CancellationToken.None)).Status);
        Assert.Equal(80, repository.Items[0].WeightKg);
    }

    [Fact]
    public async Task Create_ValidatesDateLimits()
    {
        async Task<BodyMeasurementStatus> Create(DateOnly date) =>
            (await Service(user).CreateAsync(date, Weight, CancellationToken.None)).Status;

        Assert.Equal(BodyMeasurementStatus.InvalidDate, await Create(Today.AddDays(1)));
        Assert.Equal(BodyMeasurementStatus.InvalidDate, await Create(new DateOnly(1899, 12, 31)));
        Assert.Empty(repository.Items);
        Assert.Equal(BodyMeasurementStatus.Success, await Create(Today));
        Assert.Equal(BodyMeasurementStatus.Success, await Create(Today.AddYears(-1)));
    }

    [Fact]
    public async Task CreateAndUpdate_RejectEmptyMeasurement()
    {
        var empty = Weight with { WeightKg = null };
        Assert.Equal(BodyMeasurementStatus.InvalidValues, (await Service(user).CreateAsync(Today, empty, CancellationToken.None)).Status);
        var created = await Service(user).CreateAsync(Today, Weight, CancellationToken.None);
        Assert.Equal(BodyMeasurementStatus.InvalidValues,
            (await Service(user).UpdateAsync(created.Measurement!.Id, Today, empty, CancellationToken.None)).Status);
    }

    [Fact]
    public async Task Save_ReportsDuplicateDate()
    {
        repository.Duplicate = true;
        var result = await Service(user).CreateAsync(Today, Weight, CancellationToken.None);
        Assert.Equal(BodyMeasurementStatus.DuplicateDate, result.Status);
        Assert.Null(result.Measurement);
    }

    [Fact]
    public async Task List_RequiresAuthenticatedUser() =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => Service(null).ListAsync(CancellationToken.None));

    private BodyMeasurementService Service(Guid? id) => new(repository, new CurrentUser(id), new Clock());

    private sealed class Repository : IBodyMeasurementRepository
    {
        public List<BodyMeasurement> Items { get; } = [];
        public bool Duplicate { get; set; }
        public Task<IReadOnlyList<BodyMeasurement>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<BodyMeasurement>>(Items.Where(item => item.UserId == userId).ToList());
        public Task<BodyMeasurement?> FindAsync(Guid userId, int id, CancellationToken cancellationToken) =>
            Task.FromResult(Items.SingleOrDefault(item => item.UserId == userId && item.Id == id));
        public Task<decimal?> FindWeightAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
            Task.FromResult<decimal?>(null);
        public void Add(BodyMeasurement measurement) => Items.Add(measurement);
        public Task<bool> TrySaveAsync(CancellationToken cancellationToken) => Task.FromResult(!Duplicate);
    }

    private sealed class Clock : IClock { public DateTimeOffset UtcNow => Now; }
    private sealed class CurrentUser(Guid? id) : ICurrentUser
    {
        public Guid? UserId => id;
        public Guid? SessionId => null;
    }
}
