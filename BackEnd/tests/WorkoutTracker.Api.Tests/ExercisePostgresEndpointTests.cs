using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Exercises;
using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Api.Tests;

public sealed class ExercisePostgresEndpointTests
{
    [Fact]
    public async Task Endpoints_EnforceValidationOwnershipAndLifecycle()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test")
            .WithUsername("admin")
            .WithPassword("test-only-password")
            .Build();
        await postgres.StartAsync();
        await using var factory = new MuscleGroupPostgresApiFactory(postgres.GetConnectionString());
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        int groupA, groupA2, inactiveGroup, groupB;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>();
            await db.Database.MigrateAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            db.Users.AddRange(
                new WorkoutTrackerUser { Id = userA, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1" },
                new WorkoutTrackerUser { Id = userB, Name = "B", TermsVersion = "1", PrivacyPolicyVersion = "1" });
            var a = MuscleGroup.Create(userA, "Peito", null);
            var a2 = MuscleGroup.Create(userA, "Costas", null);
            var inactive = MuscleGroup.Create(userA, "Inativo", null);
            inactive.SetActive(false);
            var b = MuscleGroup.Create(userB, "Outro", null);
            db.MuscleGroups.AddRange(a, a2, inactive, b);
            await db.SaveChangesAsync();
            groupA = a.Id;
            groupA2 = a2.Id;
            inactiveGroup = inactive.Id;
            groupB = b.Id;
        }

        using var aClient = factory.CreateClient();
        using var bClient = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await aClient.GetAsync("/api/exercises")).StatusCode);
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        aClient.DefaultRequestHeaders.Authorization = Token(issuer, userA);
        bClient.DefaultRequestHeaders.Authorization = Token(issuer, userB);

        Assert.Equal(HttpStatusCode.BadRequest, (await aClient.PostAsJsonAsync("/api/exercises", new { name = "Supino" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupA, name = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupA, name = new string('x', 101) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupA, name = "Supino", description = new string('x', 501) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupA, name = "Supino", imageReference = "outra-conta" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = int.MaxValue, name = "Supino" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupB, name = "Supino" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = inactiveGroup, name = "Supino" })).StatusCode);

        var created = await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupA, name = "Supino", userId = userB });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var first = (await created.Content.ReadFromJsonAsync<ExerciseResponse>())!;
        Assert.Equal($"/api/exercises/{first.Id}", created.Headers.Location!.PathAndQuery);
        Assert.True(first.IsActive);
        Assert.Equal("Peito", first.MuscleGroupName);
        Assert.Null(first.ImageReference);
        var duplicate = await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupA, name = "Supino" });
        Assert.Equal(HttpStatusCode.Created, duplicate.StatusCode);
        Assert.Equal(2, (await aClient.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises"))!.Length);
        Assert.Empty((await bClient.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises?includeInactive=true"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await bClient.GetAsync($"/api/exercises/{first.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bClient.PutAsJsonAsync($"/api/exercises/{first.Id}", new { muscleGroupId = groupB, name = "Ataque" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}", new { muscleGroupId = groupB, name = "Ataque" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}", new { muscleGroupId = int.MaxValue, name = "Ataque" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}", new { muscleGroupId = inactiveGroup, name = "Ataque" })).StatusCode);

        var updated = await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}", new { muscleGroupId = groupA2, name = "Remada", description = "Dorsal" });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var response = (await updated.Content.ReadFromJsonAsync<ExerciseResponse>())!;
        Assert.Equal(groupA2, response.MuscleGroupId);
        Assert.Equal("Costas", response.MuscleGroupName);
        Assert.Equal("Remada", (await aClient.GetFromJsonAsync<ExerciseResponse>($"/api/exercises/{first.Id}"))!.Name);
        Assert.Equal(HttpStatusCode.BadRequest, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { isActive = false })).StatusCode);
        Assert.Single((await aClient.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises"))!);
        Assert.Equal(2, (await aClient.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises?includeInactive=true"))!.Length);
        Assert.False((await aClient.GetFromJsonAsync<ExerciseResponse>($"/api/exercises/{first.Id}"))!.IsActive);
        Assert.Equal(HttpStatusCode.NotFound, (await bClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { isActive = true })).StatusCode);
        Assert.Equal(2, (await aClient.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises"))!.Length);

        Assert.Equal(HttpStatusCode.OK, (await aClient.PutAsJsonAsync($"/api/muscle-groups/{groupA2}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}", new { muscleGroupId = groupA2, name = "Remada" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { isActive = true })).StatusCode);
        Assert.Equal("Costas", (await aClient.GetFromJsonAsync<ExerciseResponse>($"/api/exercises/{first.Id}"))!.MuscleGroupName);
    }

    private static AuthenticationHeaderValue Token(ITokenIssuer issuer, Guid userId)
    {
        var account = new AccountRecord(userId, "Teste", "test@example.test", true, true, DateTimeOffset.UtcNow, null);
        return new AuthenticationHeaderValue("Bearer", issuer.Issue(account, Guid.NewGuid()).Value);
    }
}
