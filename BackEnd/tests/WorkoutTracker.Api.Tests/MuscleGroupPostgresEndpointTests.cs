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
        var defaults = (await a.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups"))!.Where(item => item.IsDefault).ToArray();
        var defaultsB = (await b.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups"))!.Where(item => item.IsDefault).ToArray();
        var images = new Dictionary<string, string>
        {
            ["Peito"] = "peito", ["Costas"] = "costa", ["Pernas"] = "perna",
            ["Bíceps"] = "biceps", ["Tríceps"] = "triceps", ["Abdômen"] = "abdominal",
            ["Ombros"] = "ombro", ["Alongamento"] = "alongamento", ["Cardio"] = "cardio"
        };
        Assert.Equal(9, defaults.Length);
        foreach (var (name, image) in images)
        {
            var shared = Assert.Single(defaults, item => item.Name == name);
            Assert.Equal($"/assets/img/grupo_muscular/{image}.png", shared.ImageReference);
            Assert.Equal(shared.ImageReference, Assert.Single(defaultsB, item => item.Id == shared.Id).ImageReference);
        }
        foreach (var name in new[] { "Alongamento", "Cardio" })
        {
            var shared = Assert.Single(defaults, item => item.Name == name);
            Assert.True(shared.IsActive);
            Assert.Equal(HttpStatusCode.NotFound, (await a.PutAsJsonAsync($"/api/muscle-groups/{shared.Id}", new { name = "Mudança" })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/muscle-groups/{shared.Id}/active", new { isActive = false })).StatusCode);
            Assert.Equal(HttpStatusCode.Created, (await a.PostAsJsonAsync("/api/exercises", new { muscleGroupId = shared.Id, name = "Exercício pessoal" })).StatusCode);
        }
        var created = await a.PostAsJsonAsync("/api/muscle-groups", new { name = "Peito", userId = userB });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var group = (await created.Content.ReadFromJsonAsync<MuscleGroupResponse>())!;
        Assert.Null(group.ImageReference);
        Assert.DoesNotContain((await b.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups?includeInactive=true"))!, item => !item.IsDefault);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/muscle-groups/{group.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/muscle-groups/{group.Id}", new { name = "Ataque" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/muscle-groups/{group.Id}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/muscle-groups/{group.Id}", new { name = "Costas" })).StatusCode);
        Assert.Equal("Costas", (await a.GetFromJsonAsync<MuscleGroupResponse>($"/api/muscle-groups/{group.Id}"))!.Name);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/muscle-groups/{group.Id}/active", new { isActive = false })).StatusCode);
        Assert.DoesNotContain((await a.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups"))!, item => !item.IsDefault);
        Assert.Single((await a.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups?includeInactive=true"))!, item => !item.IsDefault);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/muscle-groups/{group.Id}/active", new { isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/muscle-groups/{group.Id}/active", new { isActive = true })).StatusCode);
        Assert.Single((await a.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups"))!, item => !item.IsDefault);
    }

    private static AuthenticationHeaderValue Token(ITokenIssuer issuer, Guid userId)
    {
        var account = new AccountRecord(userId, "Teste", "test@example.test", true, true, DateTimeOffset.UtcNow, null);
        return new AuthenticationHeaderValue("Bearer", issuer.Issue(account, Guid.NewGuid()).Value);
    }
}

internal sealed class MuscleGroupPostgresApiFactory(string connectionString, string? imagePath = null) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
        if (imagePath is not null) builder.UseSetting("ExerciseImages:Path", imagePath);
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
