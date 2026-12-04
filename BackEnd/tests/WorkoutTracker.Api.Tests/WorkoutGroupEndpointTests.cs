using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.WorkoutGroups;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Api.Tests;

public sealed class WorkoutGroupEndpointTests
{
    [Fact]
    public async Task Endpoints_ValidateAndIsolateAllOperations()
    {
        await using var factory = new WorkoutGroupApiFactory();
        using var a = factory.CreateClient();
        using var b = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await a.GetAsync("/api/workout-groups")).StatusCode);
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        a.DefaultRequestHeaders.Authorization = Token(issuer, userA);
        b.DefaultRequestHeaders.Authorization = Token(issuer, userB);

        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/workout-groups", new { name = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/workout-groups", new { name = new string('a', 101) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/workout-groups", new { name = "Grupo", description = new string('a', 501) })).StatusCode);
        var created = await a.PostAsJsonAsync("/api/workout-groups", new { name = "Grupo", userId = userB });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var first = (await created.Content.ReadFromJsonAsync<WorkoutGroupResponse>())!;
        Assert.True(first.IsCurrent);
        Assert.Equal($"/api/workout-groups/{first.Id}", created.Headers.Location!.PathAndQuery);
        var second = (await (await a.PostAsJsonAsync("/api/workout-groups", new { name = "Grupo" })).Content.ReadFromJsonAsync<WorkoutGroupResponse>())!;
        Assert.False(second.IsCurrent);
        var bGroup = (await (await b.PostAsJsonAsync("/api/workout-groups", new { name = "Outro" })).Content.ReadFromJsonAsync<WorkoutGroupResponse>())!;
        Assert.True(bGroup.IsCurrent);
        Assert.Equal(2, (await a.GetFromJsonAsync<WorkoutGroupResponse[]>("/api/workout-groups"))!.Length);
        Assert.Single((await b.GetFromJsonAsync<WorkoutGroupResponse[]>("/api/workout-groups"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/workout-groups/{first.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/workout-groups/{first.Id}", new { name = "Ataque" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/workout-groups/{first.Id}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsync($"/api/workout-groups/{first.Id}/current", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PutAsJsonAsync($"/api/workout-groups/{first.Id}/active", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/workout-groups/{second.Id}", new { name = "Alterado" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsync($"/api/workout-groups/{second.Id}/current", null)).StatusCode);
        Assert.False((await a.GetFromJsonAsync<WorkoutGroupResponse>($"/api/workout-groups/{first.Id}"))!.IsCurrent);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/workout-groups/{second.Id}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await a.PutAsync($"/api/workout-groups/{second.Id}/current", null)).StatusCode);
        Assert.DoesNotContain((await a.GetFromJsonAsync<WorkoutGroupResponse[]>("/api/workout-groups"))!, group => group.IsCurrent);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/workout-groups/{second.Id}/active", new { isActive = true })).StatusCode);
        Assert.False((await a.GetFromJsonAsync<WorkoutGroupResponse>($"/api/workout-groups/{second.Id}"))!.IsCurrent);
        var third = (await (await a.PostAsJsonAsync("/api/workout-groups", new { name = "Novo" })).Content.ReadFromJsonAsync<WorkoutGroupResponse>())!;
        Assert.False(third.IsCurrent);
        Assert.True((await b.GetFromJsonAsync<WorkoutGroupResponse>($"/api/workout-groups/{bGroup.Id}"))!.IsCurrent);
    }

    private static AuthenticationHeaderValue Token(ITokenIssuer issuer, Guid userId)
    {
        var account = new AccountRecord(userId, "Teste", "test@example.test", true, true, DateTimeOffset.UtcNow, null);
        return new AuthenticationHeaderValue("Bearer", issuer.Issue(account, Guid.NewGuid()).Value);
    }
}

internal sealed class WorkoutGroupApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=api_test;Username=test;Password=test");
        builder.UseSetting("Jwt:Issuer", "WorkoutTracker.Api.Tests");
        builder.UseSetting("Jwt:Audience", "WorkoutTracker.Api.Tests");
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(Encoding.UTF8.GetBytes("test-signing-key-for-integration-only-32-bytes")));
        builder.UseSetting("Jwt:AccessTokenMinutes", "15");
        builder.UseSetting("Session:IdleTimeoutMinutes", "120");
        builder.UseSetting("Session:AbsoluteLifetimeDays", "30");
        builder.UseSetting("Session:RefreshCookieName", "test_refresh");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IRefreshSessionService>();
            services.AddSingleton<IRefreshSessionService, StubRefreshSessionService>();
            services.RemoveAll<IWorkoutGroupRepository>();
            services.AddSingleton<IWorkoutGroupRepository, InMemoryWorkoutGroupRepository>();
        });
    }
}

internal sealed class InMemoryWorkoutGroupRepository : IWorkoutGroupRepository
{
    private readonly List<WorkoutGroup> groups = [];
    public Task<IReadOnlyList<WorkoutGroup>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<WorkoutGroup>>(groups.Where(group => group.UserId == userId).ToList());
    public Task<WorkoutGroup?> FindAsync(Guid userId, int id, CancellationToken cancellationToken) =>
        Task.FromResult(groups.SingleOrDefault(group => group.UserId == userId && group.Id == id));
    public Task<WorkoutGroup?> FindCurrentAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(groups.SingleOrDefault(group => group.UserId == userId && group.IsCurrent));
    public Task<bool> AnyAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(groups.Any(group => group.UserId == userId));
    public void Add(WorkoutGroup group)
    {
        typeof(WorkoutGroup).GetProperty(nameof(WorkoutGroup.Id))!.SetValue(group, groups.Count + 1);
        groups.Add(group);
    }
    public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task<T> WithUserLockAsync<T>(Guid userId, Func<Task<T>> action, CancellationToken cancellationToken) => action();
}
