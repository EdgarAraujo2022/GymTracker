using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.BodyMeasurements;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Api.Tests;

public sealed class BodyMeasurementEndpointTests
{
    private const string Url = "/api/body-measurements";

    [Fact]
    public async Task Endpoints_ValidateAndIsolateAllOperations()
    {
        await using var baseFactory = new MuscleGroupApiFactory();
        await using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IBodyMeasurementRepository>();
            services.AddSingleton<IBodyMeasurementRepository, InMemoryBodyMeasurementRepository>();
        }));
        using var a = factory.CreateClient();
        using var b = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await a.GetAsync(Url)).StatusCode);
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var userB = Guid.NewGuid();
        a.DefaultRequestHeaders.Authorization = Token(issuer, Guid.NewGuid());
        b.DefaultRequestHeaders.Authorization = Token(issuer, userB);

        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync(Url, new { weightKg = 80 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync(Url, new { measuredOn = "2026-01-10" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync(Url, new { measuredOn = "2026-01-10", weightKg = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync(Url, new { measuredOn = "2026-01-10", neckCm = 39.123m })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync(Url, new { measuredOn = "9999-01-10", weightKg = 80 })).StatusCode);

        var created = await a.PostAsJsonAsync(Url, new { measuredOn = "2026-01-10", weightKg = 80.5m, abdomenCm = 88, userId = userB });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var first = (await created.Content.ReadFromJsonAsync<BodyMeasurementResponse>())!;
        Assert.Equal($"{Url}/{first.Id}", created.Headers.Location!.PathAndQuery);
        Assert.Equal(new DateOnly(2026, 1, 10), first.MeasuredOn);
        Assert.Equal(80.5m, first.WeightKg);
        Assert.Equal(88, first.AbdomenCm);
        Assert.Null(first.NeckCm);

        Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync(Url, new { measuredOn = "2026-01-10", weightKg = 81 })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await a.PostAsJsonAsync(Url, new { measuredOn = "2026-02-10", weightKg = 79 })).StatusCode);
        Assert.Equal([79m, 80.5m], (await a.GetFromJsonAsync<BodyMeasurementResponse[]>(Url))!.Select(item => item.WeightKg!.Value));

        Assert.Empty((await b.GetFromJsonAsync<BodyMeasurementResponse[]>(Url))!);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"{Url}/{first.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"{Url}/{first.Id}", new { measuredOn = "2026-01-10", weightKg = 1 })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"{Url}/{first.Id}", new { measuredOn = "2026-01-11", weightKg = 80 })).StatusCode);
        var updated = (await a.GetFromJsonAsync<BodyMeasurementResponse>($"{Url}/{first.Id}"))!;
        Assert.Equal(new DateOnly(2026, 1, 11), updated.MeasuredOn);
        Assert.Null(updated.AbdomenCm);

        var exam = new { examType = "InBodyMyNutri", bodyFatPercent = 24.4m, basalMetabolicRateKcal = 1961, leanTrunkKg = 32.48m };
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync(Url, new { measuredOn = "2026-03-10", neckCm = 39, composition = exam })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync(Url, new { measuredOn = "2026-03-10", weightKg = 97, composition = new { examType = "Outro", score = 80 } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync(Url, new { measuredOn = "2026-03-10", weightKg = 97, composition = new { score = 80 } })).StatusCode);
        var imported = await a.PostAsJsonAsync(Url, new { measuredOn = "2026-03-10", weightKg = 97.4m, composition = exam });
        Assert.Equal(HttpStatusCode.Created, imported.StatusCode);
        Assert.Contains("\"examType\":\"InBodyMyNutri\"", await imported.Content.ReadAsStringAsync());
        var composition = (await imported.Content.ReadFromJsonAsync<BodyMeasurementResponse>())!.Composition!;
        Assert.Equal(24.4m, composition.BodyFatPercent);
        Assert.Equal(1961, composition.BasalMetabolicRateKcal);
        Assert.Equal(32.48m, composition.LeanTrunkKg);
        Assert.Null(composition.Score);
    }

    private static AuthenticationHeaderValue Token(ITokenIssuer issuer, Guid userId)
    {
        var account = new AccountRecord(userId, "Teste", "test@example.test", true, true, DateTimeOffset.UtcNow, null);
        return new AuthenticationHeaderValue("Bearer", issuer.Issue(account, Guid.NewGuid()).Value);
    }

    private sealed class InMemoryBodyMeasurementRepository : IBodyMeasurementRepository
    {
        private readonly List<BodyMeasurement> items = [];
        private BodyMeasurement? added;
        private int nextId = 1;
        public Task<IReadOnlyList<BodyMeasurement>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<BodyMeasurement>>(items.Where(item => item.UserId == userId).OrderByDescending(item => item.MeasuredOn).ToList());
        public Task<BodyMeasurement?> FindAsync(Guid userId, int id, CancellationToken cancellationToken) =>
            Task.FromResult(items.SingleOrDefault(item => item.UserId == userId && item.Id == id));
        public Task<decimal?> FindWeightAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
            Task.FromResult<decimal?>(null);
        public void Add(BodyMeasurement measurement) => added = measurement;
        public Task<bool> TrySaveAsync(CancellationToken cancellationToken)
        {
            if (added is not { } measurement) return Task.FromResult(true);
            added = null;
            if (items.Any(item => item.UserId == measurement.UserId && item.MeasuredOn == measurement.MeasuredOn)) return Task.FromResult(false);
            typeof(BodyMeasurement).GetProperty(nameof(BodyMeasurement.Id))!.SetValue(measurement, nextId++);
            items.Add(measurement);
            return Task.FromResult(true);
        }
    }
}
