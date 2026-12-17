using System.Net;
using System.Net.Http.Json;

namespace WorkoutTracker.Api.Tests;

public sealed class WorkoutExecutionEndpointTests
{
    [Fact]
    public async Task HomeWorkoutAndExecutionEndpoints_RequireAuthentication()
    {
        await using var factory = new WorkoutGroupApiFactory();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/home?month=12&year=2026")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/workouts")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(
            "/api/workouts", new { workoutGroupId = 1, name = "Treino", order = 1, exercises = new[] { new { exerciseId = 1, order = 1, sets = 3, repetitions = "10", restSeconds = 60 } } })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(
            "/api/workout-executions", new { workoutId = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/workout-executions/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync(
            "/api/workout-executions/1/exercises/1/sets/1", new { load = 20, repetitions = 10 })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync(
            "/api/workout-executions/1/exercises/1/sets/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/workout-executions/1/finish", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync("/api/workout-executions/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync(
            "/api/home/workout-groups/1/cycle/reset", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync(
            "/api/home/workout-groups/1/cycle/next", null)).StatusCode);
    }
}
