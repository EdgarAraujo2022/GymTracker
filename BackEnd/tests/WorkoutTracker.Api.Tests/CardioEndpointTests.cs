using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Cardio;
using WorkoutTracker.Application.Features.Home;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Api.Tests;

public sealed class CardioEndpointTests
{
    [Fact]
    public async Task Endpoints_EnforceOwnershipValidateAndRecordManualCardio()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test").WithUsername("admin").WithPassword("test-only-password").Build();
        await postgres.StartAsync();
        await using var factory = new MuscleGroupPostgresApiFactory(postgres.GetConnectionString());
        var user = Guid.NewGuid();
        var other = Guid.NewGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>();
            await db.Database.MigrateAsync();
            db.Users.AddRange(
                new WorkoutTrackerUser { Id = user, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1" },
                new WorkoutTrackerUser { Id = other, Name = "B", TermsVersion = "1", PrivacyPolicyVersion = "1" });
            await db.SaveChangesAsync();
        }
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        using var a = factory.CreateClient();
        using var b = factory.CreateClient();
        using var anonymous = factory.CreateClient();
        a.DefaultRequestHeaders.Authorization = Token(issuer, user);
        b.DefaultRequestHeaders.Authorization = Token(issuer, other);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/cardio/exercises")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await a.GetAsync("/api/cardio/active")).StatusCode);
        var exercise = Assert.Single((await a.GetFromJsonAsync<CardioExerciseResponse[]>("/api/cardio/exercises"))!, item => item.Name == "Esteira");
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/cardio/manual", new { exerciseId = exercise.Id, durationSeconds = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/cardio/manual", new { exerciseId = exercise.Id, durationSeconds = 10, distanceKm = 1.2345m })).StatusCode);
        var created = await a.PostAsJsonAsync("/api/cardio/manual", new { exerciseId = exercise.Id, durationSeconds = 60, distanceKm = 0.5m });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);
        var result = (await created.Content.ReadFromJsonAsync<CardioResponse>())!;
        Assert.Equal(TimeSpan.FromMinutes(1).Ticks, result.ElapsedTicks);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/cardio/{result.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await a.DeleteAsync($"/api/cardio/{result.Id}")).StatusCode);
        var now = DateTimeOffset.UtcNow;
        var home = await a.GetFromJsonAsync<HomeResponse>($"/api/home?month={now.Month}&year={now.Year}");
        Assert.Contains(home!.Calendar, item => item.Type == "Cardio" && item.ExecutionId == result.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync($"/api/cardio/history/{result.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await a.DeleteAsync($"/api/cardio/history/{result.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await a.GetAsync($"/api/cardio/{result.Id}")).StatusCode);
    }

    private static AuthenticationHeaderValue Token(ITokenIssuer issuer, Guid userId)
    {
        var account = new AccountRecord(userId, "Teste", "test@example.test", true, true, DateTimeOffset.UtcNow, null);
        return new AuthenticationHeaderValue("Bearer", issuer.Issue(account, Guid.NewGuid()).Value);
    }
}
