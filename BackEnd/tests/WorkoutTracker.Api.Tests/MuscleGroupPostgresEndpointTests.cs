using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.MuscleGroups;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Api.Tests;

public sealed class MuscleGroupPostgresEndpointTests
{
    [Fact]
    public async Task Endpoints_EnforceOwnershipWithRealPostgres()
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
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>();
            await db.Database.MigrateAsync();
            db.Users.AddRange(
                new WorkoutTrackerUser { Id = userA, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1" },
                new WorkoutTrackerUser { Id = userB, Name = "B", TermsVersion = "1", PrivacyPolicyVersion = "1" });
            await db.SaveChangesAsync();
        }

        using var a = factory.CreateClient();
        using var b = factory.CreateClient();
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        a.DefaultRequestHeaders.Authorization = Token(issuer, userA);
        b.DefaultRequestHeaders.Authorization = Token(issuer, userB);
        var created = await a.PostAsJsonAsync("/api/muscle-groups", new { name = "Peito", userId = userB });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var group = (await created.Content.ReadFromJsonAsync<MuscleGroupResponse>())!;
        Assert.Empty((await b.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups?includeInactive=true"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/muscle-groups/{group.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/muscle-groups/{group.Id}", new { name = "Ataque" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/muscle-groups/{group.Id}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/muscle-groups/{group.Id}", new { name = "Costas" })).StatusCode);
        Assert.Equal("Costas", (await a.GetFromJsonAsync<MuscleGroupResponse>($"/api/muscle-groups/{group.Id}"))!.Name);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/muscle-groups/{group.Id}/active", new { isActive = false })).StatusCode);
        Assert.Empty((await a.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups"))!);
        Assert.Single((await a.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups?includeInactive=true"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/muscle-groups/{group.Id}/active", new { isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/muscle-groups/{group.Id}/active", new { isActive = true })).StatusCode);
        Assert.Single((await a.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups"))!);
    }

    private static AuthenticationHeaderValue Token(ITokenIssuer issuer, Guid userId)
    {
        var account = new AccountRecord(userId, "Teste", "test@example.test", true, true, DateTimeOffset.UtcNow, null);
        return new AuthenticationHeaderValue("Bearer", issuer.Issue(account, Guid.NewGuid()).Value);
    }
}

internal sealed class MuscleGroupPostgresApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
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
        });
    }
}
