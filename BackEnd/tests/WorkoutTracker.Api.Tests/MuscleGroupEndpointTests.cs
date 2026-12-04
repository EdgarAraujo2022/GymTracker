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
using WorkoutTracker.Application.Features.MuscleGroups;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Api.Tests;

public sealed class MuscleGroupEndpointTests
{
    [Fact]
    public async Task Endpoints_ValidateAndIsolateAllOperations()
    {
        await using var factory = new MuscleGroupApiFactory();
        using var a = factory.CreateClient();
        using var b = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await a.GetAsync("/api/muscle-groups")).StatusCode);
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        a.DefaultRequestHeaders.Authorization = Token(issuer, userA);
        b.DefaultRequestHeaders.Authorization = Token(issuer, userB);

        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/muscle-groups", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/muscle-groups", new { name = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/muscle-groups", new { name = new string('a', 101) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/muscle-groups", new { name = "Peito", description = new string('a', 501) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/muscle-groups", new { name = "Peito", imageReference = "outra-conta" })).StatusCode);
        var created = await a.PostAsJsonAsync("/api/muscle-groups", new { name = "Peito", userId = userB });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var first = (await created.Content.ReadFromJsonAsync<MuscleGroupResponse>())!;
        Assert.Equal($"/api/muscle-groups/{first.Id}", created.Headers.Location!.PathAndQuery);
        Assert.True(first.IsActive);
        Assert.Null(first.ImageReference);
        var second = (await (await a.PostAsJsonAsync("/api/muscle-groups", new { name = "Peito" })).Content.ReadFromJsonAsync<MuscleGroupResponse>())!;
        var bGroup = (await (await b.PostAsJsonAsync("/api/muscle-groups", new { name = "Outro" })).Content.ReadFromJsonAsync<MuscleGroupResponse>())!;
        Assert.Equal(2, (await a.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups"))!.Length);
        Assert.Single((await b.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups?includeInactive=true"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/muscle-groups/{first.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/muscle-groups/{first.Id}", new { name = "Ataque" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/muscle-groups/{first.Id}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PutAsJsonAsync($"/api/muscle-groups/{first.Id}/active", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/muscle-groups/{first.Id}", new { name = "Costas", description = "Dorsal" })).StatusCode);
        Assert.Equal("Costas", (await a.GetFromJsonAsync<MuscleGroupResponse>($"/api/muscle-groups/{first.Id}"))!.Name);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/muscle-groups/{second.Id}/active", new { isActive = false })).StatusCode);
        Assert.Single((await a.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups"))!);
        Assert.Equal(2, (await a.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups?includeInactive=true"))!.Length);
        Assert.False((await a.GetFromJsonAsync<MuscleGroupResponse>($"/api/muscle-groups/{second.Id}"))!.IsActive);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/muscle-groups/{second.Id}/active", new { isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/muscle-groups/{second.Id}/active", new { isActive = true })).StatusCode);
        Assert.Equal(2, (await a.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups"))!.Length);
        Assert.True((await b.GetFromJsonAsync<MuscleGroupResponse>($"/api/muscle-groups/{bGroup.Id}"))!.IsActive);
    }

    private static AuthenticationHeaderValue Token(ITokenIssuer issuer, Guid userId)
    {
        var account = new AccountRecord(userId, "Teste", "test@example.test", true, true, DateTimeOffset.UtcNow, null);
        return new AuthenticationHeaderValue("Bearer", issuer.Issue(account, Guid.NewGuid()).Value);
    }
}

internal sealed class MuscleGroupApiFactory : WebApplicationFactory<Program>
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
            services.RemoveAll<IMuscleGroupRepository>();
            services.AddSingleton<IMuscleGroupRepository, InMemoryMuscleGroupRepository>();
        });
    }
}

internal sealed class InMemoryMuscleGroupRepository : IMuscleGroupRepository
{
    private readonly List<MuscleGroup> groups = [];
    public Task<IReadOnlyList<MuscleGroup>> ListAsync(Guid userId, bool includeInactive, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<MuscleGroup>>(groups.Where(group => group.UserId == userId && (includeInactive || group.IsActive)).ToList());
    public Task<MuscleGroup?> FindAsync(Guid userId, int id, CancellationToken cancellationToken) =>
        Task.FromResult(groups.SingleOrDefault(group => group.UserId == userId && group.Id == id));
    public void Add(MuscleGroup group)
    {
        typeof(MuscleGroup).GetProperty(nameof(MuscleGroup.Id))!.SetValue(group, groups.Count + 1);
        groups.Add(group);
    }
    public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
