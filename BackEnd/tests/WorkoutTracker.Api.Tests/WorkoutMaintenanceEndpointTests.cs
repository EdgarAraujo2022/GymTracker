using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using WorkoutTracker.Api.Contracts;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Home;
using WorkoutTracker.Application.Features.WorkoutExecution;
using WorkoutTracker.Application.Features.Workouts;
using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Api.Tests;

public sealed class WorkoutMaintenanceEndpointTests
{
    [Fact]
    public async Task Maintenance_ValidatesOwnershipAndPreservesHomeAndExecutionSnapshots()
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
        int groupId, otherGroupId, exerciseId, extraExerciseId, foreignExerciseId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>();
            await db.Database.MigrateAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            db.Users.AddRange(
                new WorkoutTrackerUser { Id = userA, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1" },
                new WorkoutTrackerUser { Id = userB, Name = "B", TermsVersion = "1", PrivacyPolicyVersion = "1" });
            var group = WorkoutGroup.Create(userA, "Rotina", null);
            group.Select();
            var otherGroup = WorkoutGroup.Create(userB, "Outro", null);
            var muscleA = MuscleGroup.Create(userA, "Peito", null);
            var muscleB = MuscleGroup.Create(userB, "Costas", null);
            db.WorkoutGroups.AddRange(group, otherGroup);
            db.MuscleGroups.AddRange(muscleA, muscleB);
            await db.SaveChangesAsync();
            var exercise = Exercise.Create(userA, muscleA.Id, "Supino", null);
            var extra = Exercise.Create(userA, muscleA.Id, "Crucifixo", null);
            var foreign = Exercise.Create(userB, muscleB.Id, "Remada", null);
            db.Exercises.AddRange(exercise, extra, foreign);
            await db.SaveChangesAsync();
            (groupId, otherGroupId, exerciseId, extraExerciseId, foreignExerciseId) =
                (group.Id, otherGroup.Id, exercise.Id, extra.Id, foreign.Id);
        }

        using var a = factory.CreateClient();
        using var b = factory.CreateClient();
        using var anonymous = factory.CreateClient();
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        a.DefaultRequestHeaders.Authorization = Token(issuer, userA);
        b.DefaultRequestHeaders.Authorization = Token(issuer, userB);
        var create = await a.PostAsJsonAsync("/api/workouts", new CreateWorkoutRequest
        {
            WorkoutGroupId = groupId, Name = "Treino A", Order = 1,
            Exercises = [ExerciseInput(exerciseId, 1) with { SuggestedWeight = 50.5m }]
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var workout = (await create.Content.ReadFromJsonAsync<WorkoutResponse>())!;
        Assert.Equal(50.5m, Assert.Single(workout.Exercises).SuggestedWeight);
        var url = $"/api/workouts/{workout.Id}";
        Assert.Equal(HttpStatusCode.NoContent, (await a.GetAsync($"{url}/active-execution")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"{url}/active-execution")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"{url}/active-execution")).StatusCode);
        Assert.Empty((await a.GetFromJsonAsync<ExerciseHistoryResponse[]>($"/api/exercises/{exerciseId}/history"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/exercises/{exerciseId}/history")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/api/exercises/{exerciseId}/history")).StatusCode);
        var originalAssociation = Assert.Single(workout.Exercises).Id;
        var config = new UpdateWorkoutExerciseRequest
        {
            Order = 2, Sets = 5, Repetitions = "12-15", RestSeconds = 90, Observation = "Nova configuração",
            SuggestedWeight = 75.25m
        };
        var metadata = new UpdateWorkoutRequest { Name = "Treino revisado", Description = "Peito", Order = 3 };

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PutAsJsonAsync(url, metadata)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PutAsJsonAsync($"{url}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PostAsJsonAsync($"{url}/exercises", ExerciseInput(extraExerciseId, 2))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PutAsJsonAsync($"{url}/exercises/{originalAssociation}", config)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.DeleteAsync($"{url}/exercises/{originalAssociation}")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync(url, metadata)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await b.PutAsJsonAsync($"{url}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await b.PostAsJsonAsync($"{url}/exercises", ExerciseInput(foreignExerciseId, 2))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await b.PutAsJsonAsync($"{url}/exercises/{originalAssociation}", config)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await b.DeleteAsync($"{url}/exercises/{originalAssociation}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await a.PostAsJsonAsync($"{url}/exercises", ExerciseInput(foreignExerciseId, 2))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await a.PutAsJsonAsync($"{url}/exercises/{int.MaxValue}", config)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await a.PutAsJsonAsync(url, metadata with { Name = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await a.PutAsJsonAsync(url, metadata with { Description = new string('x', 501) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await a.PutAsJsonAsync($"{url}/active", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await a.PutAsJsonAsync($"{url}/exercises/{originalAssociation}", config with { Sets = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await a.PutAsJsonAsync($"{url}/exercises/{originalAssociation}", config with { RestSeconds = null })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await a.PostAsJsonAsync($"{url}/exercises", ExerciseInput(extraExerciseId, 2) with { RestSeconds = null })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await a.PutAsJsonAsync($"{url}/exercises/{originalAssociation}", config with { SuggestedWeight = -1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await a.PutAsJsonAsync($"{url}/exercises/{originalAssociation}", config with { SuggestedWeight = 1.234m })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await a.PostAsJsonAsync($"{url}/exercises", ExerciseInput(extraExerciseId, 2) with { SuggestedWeight = -1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await a.PostAsJsonAsync($"{url}/exercises", ExerciseInput(exerciseId, 2))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await a.PostAsJsonAsync($"{url}/exercises", ExerciseInput(extraExerciseId, 1))).StatusCode);

        var started = await StartAsync(a, workout.Id);
        Assert.Equal(50.5m, Assert.Single(started.Exercises).PlannedWeight);
        var executionUrl = $"/api/workout-executions/{started.Id}";
        var snapshotJson = JsonSerializer.Serialize(started);
        Assert.Equal(snapshotJson, JsonSerializer.Serialize(
            await a.GetFromJsonAsync<WorkoutExecutionResponse>($"{url}/active-execution")));
        var updated = await a.PutAsJsonAsync(url, new
        {
            metadata.Name, metadata.Description, metadata.Order, workoutGroupId = otherGroupId, userId = userB
        });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(groupId, (await updated.Content.ReadFromJsonAsync<WorkoutResponse>())!.WorkoutGroupId);
        Assert.Equal(HttpStatusCode.OK,
            (await a.PutAsJsonAsync($"{url}/exercises/{originalAssociation}", config)).StatusCode);
        var addition = await a.PostAsJsonAsync($"{url}/exercises", ExerciseInput(extraExerciseId, 1) with { SuggestedWeight = 60m });
        Assert.Equal(HttpStatusCode.Created, addition.StatusCode);
        var added = (await addition.Content.ReadFromJsonAsync<WorkoutResponse>())!;
        Assert.Equal(new[] { 1, 2 }, added.Exercises.Select(item => item.Order));
        var prescription = Assert.Single(added.Exercises, item => item.Id == originalAssociation);
        Assert.Equal(config.Sets, prescription.Sets);
        Assert.Equal(config.Repetitions, prescription.Repetitions);
        Assert.Equal(config.RestSeconds, prescription.RestSeconds);
        Assert.Equal(config.Observation, prescription.Observation);
        Assert.Equal(75.25m, prescription.SuggestedWeight);
        Assert.Equal(HttpStatusCode.Conflict,
            (await a.PutAsJsonAsync($"{url}/exercises/{originalAssociation}", config with { Order = 1 })).StatusCode);
        var home = await HomeAsync(a);
        var homeCard = Assert.Single(home.WorkoutSequence);
        Assert.Equal(2, homeCard.ExerciseCount);
        Assert.Equal("Treino revisado", homeCard.Name);
        Assert.Equal("Peito", homeCard.Description);
        Assert.True(homeCard.IsInProgress);
        Assert.Equal(3, homeCard.Order);

        Assert.Equal(HttpStatusCode.NoContent,
            (await a.DeleteAsync($"{url}/exercises/{originalAssociation}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await a.PutAsJsonAsync($"{url}/exercises/{originalAssociation}", config)).StatusCode);
        Assert.Equal(1, Assert.Single((await HomeAsync(a)).WorkoutSequence).ExerciseCount);
        Assert.Equal(snapshotJson, JsonSerializer.Serialize(
            await a.GetFromJsonAsync<WorkoutExecutionResponse>(executionUrl)));
        Assert.Equal(snapshotJson, JsonSerializer.Serialize(
            await a.GetFromJsonAsync<WorkoutExecutionResponse>($"{url}/active-execution")));
        Assert.Equal(HttpStatusCode.OK,
            (await a.PutAsJsonAsync($"{url}/active", new { isActive = false })).StatusCode);
        Assert.Empty((await a.GetFromJsonAsync<WorkoutResponse[]>("/api/workouts"))!);
        Assert.Single((await a.GetFromJsonAsync<WorkoutResponse[]>("/api/workouts?includeInactive=true"))!);
        Assert.False((await a.GetFromJsonAsync<WorkoutResponse>(url))!.IsActive);
        Assert.Empty((await b.GetFromJsonAsync<WorkoutResponse[]>("/api/workouts?includeInactive=true"))!);
        Assert.Empty((await HomeAsync(a)).WorkoutSequence);
        Assert.Equal(HttpStatusCode.Conflict,
            (await a.PostAsJsonAsync("/api/workout-executions", new { workoutId = workout.Id })).StatusCode);
        Assert.Equal(snapshotJson, JsonSerializer.Serialize(
            await a.GetFromJsonAsync<WorkoutExecutionResponse>(executionUrl)));

        var executionExerciseId = Assert.Single(started.Exercises).Id;
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PutAsJsonAsync(
            $"{executionUrl}/exercises/{executionExerciseId}/sets/1", new { load = -1, repetitions = 10 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PutAsJsonAsync(
            $"{executionUrl}/exercises/{executionExerciseId}/sets/1",
            new { load = 10000000000000000m, repetitions = 10 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync(
            $"{executionUrl}/exercises/{executionExerciseId}/sets/1", new { load = 80, repetitions = 10 })).StatusCode);
        var finished = await a.PostAsync($"{executionUrl}/finish", null);
        Assert.Equal(HttpStatusCode.OK, finished.StatusCode);
        var finishedSnapshotJson = JsonSerializer.Serialize(
            (await finished.Content.ReadFromJsonAsync<WorkoutExecutionResponse>())!);
        Assert.Equal(HttpStatusCode.NoContent, (await a.GetAsync($"{url}/active-execution")).StatusCode);
        var historicalSet = Assert.Single((await a.GetFromJsonAsync<ExerciseHistoryResponse[]>(
            $"/api/exercises/{exerciseId}/history"))!);
        Assert.Equal(started.Id, historicalSet.ExecutionId);
        Assert.Equal(80m, historicalSet.Load);
        Assert.Equal(10, historicalSet.Repetitions);
        Assert.Equal("Treino A", Assert.Single((await HomeAsync(a)).Calendar).WorkoutName);

        Assert.Equal(HttpStatusCode.OK,
            (await a.PutAsJsonAsync($"{url}/active", new { isActive = true })).StatusCode);
        var readded = await a.PostAsJsonAsync($"{url}/exercises", ExerciseInput(exerciseId, 2));
        Assert.Equal(HttpStatusCode.Created, readded.StatusCode);
        var current = (await readded.Content.ReadFromJsonAsync<WorkoutResponse>())!;
        var replacement = Assert.Single(current.Exercises, item => item.ExerciseId == exerciseId);
        Assert.NotEqual(originalAssociation, replacement.Id);
        var reactivatedHome = await HomeAsync(a);
        Assert.True(Assert.Single(reactivatedHome.WorkoutSequence).IsCompleted);
        Assert.True(reactivatedHome.CanResetCycle);
        Assert.Equal(finishedSnapshotJson, JsonSerializer.Serialize(
            await a.GetFromJsonAsync<WorkoutExecutionResponse>(executionUrl)));
        Assert.Single((await a.GetFromJsonAsync<ExerciseHistoryResponse[]>($"/api/exercises/{exerciseId}/history"))!);
        var next = await StartAsync(a, workout.Id);
        Assert.Equal("Treino revisado", next.WorkoutName);
        Assert.Equal(2, next.Exercises.Count);
        Assert.Equal(60m, Assert.Single(next.Exercises, item => item.ExerciseId == extraExerciseId).PlannedWeight);
        Assert.Null(Assert.Single(next.Exercises, item => item.ExerciseId == exerciseId).PlannedWeight);
        Assert.False((await HomeAsync(a)).CanResetCycle);

        Assert.Equal(HttpStatusCode.OK,
            (await a.PutAsJsonAsync($"/api/exercises/{exerciseId}/active", new { isActive = false })).StatusCode);
        foreach (var item in current.Exercises)
            Assert.Equal(HttpStatusCode.NoContent, (await a.DeleteAsync($"{url}/exercises/{item.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await a.PostAsJsonAsync($"{url}/exercises", ExerciseInput(exerciseId, 1))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await a.PostAsync($"/api/workout-executions/{next.Id}/finish", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await a.PostAsJsonAsync("/api/workout-executions", new { workoutId = workout.Id })).StatusCode);
        Assert.Empty((await a.GetFromJsonAsync<WorkoutResponse>(url))!.Exercises);
        Assert.Equal(0, Assert.Single((await HomeAsync(a)).WorkoutSequence).ExerciseCount);
        Assert.Equal(2, (await a.GetFromJsonAsync<WorkoutExecutionResponse>(
            $"/api/workout-executions/{next.Id}"))!.Exercises.Count);
        Assert.Equal(finishedSnapshotJson, JsonSerializer.Serialize(
            await a.GetFromJsonAsync<WorkoutExecutionResponse>(executionUrl)));

        await using var verifyScope = factory.Services.CreateAsyncScope();
        var verify = verifyScope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>();
        Assert.Equal(3, await verify.Exercises.CountAsync(item => item.UserId != null));
        Assert.Equal(3, await verify.WorkoutExercises.CountAsync());
        Assert.Equal(3, await verify.WorkoutExercises.CountAsync(item => item.IsRemoved));
        Assert.Equal(2, await verify.WorkoutExecutions.CountAsync());
        Assert.Single(await verify.WorkoutExecutionSets.ToListAsync());
    }

    private static CreateWorkoutExerciseRequest ExerciseInput(int id, int order) =>
        new() { ExerciseId = id, Order = order, Sets = 3, Repetitions = "8-10", RestSeconds = 60 };

    private static async Task<WorkoutExecutionResponse> StartAsync(HttpClient client, int workoutId)
    {
        var response = await client.PostAsJsonAsync("/api/workout-executions", new { workoutId });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<WorkoutExecutionResponse>())!;
    }

    private static async Task<HomeResponse> HomeAsync(HttpClient client)
    {
        var now = DateTimeOffset.UtcNow;
        return (await client.GetFromJsonAsync<HomeResponse>($"/api/home?month={now.Month}&year={now.Year}"))!;
    }

    private static AuthenticationHeaderValue Token(ITokenIssuer issuer, Guid userId) =>
        new("Bearer", issuer.Issue(
            new AccountRecord(userId, "Teste", "test@example.test", true, true, DateTimeOffset.UtcNow, null),
            Guid.NewGuid()).Value);
}
