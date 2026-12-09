using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Authentication;
using WorkoutTracker.Infrastructure.Persistence;
using WorkoutTracker.Infrastructure.Identity;

namespace WorkoutTracker.Api.Tests;

public sealed class AuthenticationEndpointTests(ApiApplicationFactory factory) : IClassFixture<ApiApplicationFactory>
{
    [Fact]
    public async Task ProtectedProfile_WithoutToken_ReturnsUnauthorized()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedProfile_WithValidToken_ReturnsCurrentUser()
    {
        using var client = factory.CreateClient();
        var account = ApiApplicationFactory.Account;
        var accessToken = factory.Services.GetRequiredService<ITokenIssuer>().Issue(account, Guid.NewGuid());
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);

        var response = await client.GetAsync("/api/users/me");
        var json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(account.Id.ToString(), json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(account.Email, json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnverifiedMode_RegistersSignsInAndBlocksAccessWhenDisabled()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test").WithUsername("admin").WithPassword("test-only-password").Build();
        await postgres.StartAsync();
        await using var enabled = new RealAuthenticationFactory(postgres.GetConnectionString(), true);
        await using (var scope = enabled.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>().Database.MigrateAsync();
        }

        using var client = enabled.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:4200");
        var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Test", email = "test@example.test", password = "password-test",
            termsAccepted = true, termsVersion = "test", privacyPolicyVersion = "test"
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        Assert.False((await registration.Content.ReadFromJsonAsync<RegistrationResponse>())!.EmailConfirmationRequired);
        await using (var scope = enabled.Services.CreateAsyncScope())
        {
            var user = await scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>().Users.SingleAsync();
            Assert.False(user.EmailConfirmed);
        }

        foreach (var endpoint in new[] { "password/forgot", "email-confirmation", "email-confirmation/resend" })
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable,
                (await client.PostAsJsonAsync($"/api/auth/{endpoint}", new { email = "test@example.test" })).StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable,
                (await client.PostAsJsonAsync($"/api/auth/{endpoint}", new { email = "unknown@example.test" })).StatusCode);
        }

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = "test@example.test", password = "password-test" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var session = (await login.Content.ReadFromJsonAsync<WorkoutTracker.Api.Controllers.SessionResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/auth/refresh", null)).StatusCode);

        await using var disabled = new RealAuthenticationFactory(postgres.GetConnectionString(), false);
        using var blocked = disabled.CreateClient();
        blocked.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await blocked.GetAsync("/api/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await blocked.PostAsJsonAsync("/api/auth/login", new { email = "test@example.test", password = "password-test" })).StatusCode);
    }

    [Fact]
    public async Task GoogleLogin_RequiresConsentAndNeverLinksAnExistingEmail()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test").WithUsername("admin").WithPassword("test-only-password").Build();
        await postgres.StartAsync();
        await using var baseFactory = new RealAuthenticationFactory(postgres.GetConnectionString(), true);
        await using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Authentication:Google:ClientId", "client-id");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IGoogleTokenVerifier>();
                services.AddSingleton<IGoogleTokenVerifier, FakeGoogleVerifier>();
            });
        });
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>();
            await db.Database.MigrateAsync();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<WorkoutTrackerUser>>();
            var existing = new WorkoutTrackerUser
            {
                UserName = "existing@example.test", Email = "existing@example.test", Name = "Existing",
                TermsVersion = "test", PrivacyPolicyVersion = "test", TermsAcceptedAt = DateTimeOffset.UtcNow
            };
            Assert.True((await users.CreateAsync(existing, "password-test")).Succeeded);
        }

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:4200");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/google/challenge")).StatusCode);
        var noConsent = await client.PostAsJsonAsync("/api/auth/google", new { credential = "new", termsAccepted = false });
        Assert.Equal(HttpStatusCode.OK, noConsent.StatusCode);
        Assert.True((await noConsent.Content.ReadFromJsonAsync<GoogleResponse>())!.ConsentRequired);
        await using (var scope = factory.Services.CreateAsyncScope())
            Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>().Users.CountAsync());

        var created = await client.PostAsJsonAsync("/api/auth/google", new
        {
            credential = "new", termsAccepted = true, termsVersion = "test", privacyPolicyVersion = "test"
        });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Assert.NotNull((await created.Content.ReadFromJsonAsync<GoogleResponse>())!.Session);
        var deletedCookie = Assert.Single(created.Headers.GetValues("Set-Cookie"),
            cookie => cookie.StartsWith("wt_google_nonce=", StringComparison.Ordinal));
        Assert.Contains("expires=", deletedCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("max-age=600", deletedCookie, StringComparison.OrdinalIgnoreCase);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == "new@example.test");
            Assert.True(user.EmailConfirmed);
            Assert.Null(user.PasswordHash);
            Assert.Equal("test", user.TermsVersion);
            Assert.Equal(1, await db.UserLogins.CountAsync());
        }

        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync("/api/auth/google", new { credential = "new" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/google/challenge")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/google", new { credential = "new" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/google/challenge")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync("/api/auth/google", new { credential = "existing" })).StatusCode);
        await using (var scope = factory.Services.CreateAsyncScope())
            Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>().UserLogins.CountAsync());

        using var noOrigin = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        Assert.Equal(HttpStatusCode.Forbidden,
            (await noOrigin.PostAsJsonAsync("/api/auth/google", new { credential = "new" })).StatusCode);
    }

    private sealed record RegistrationResponse(bool EmailConfirmationRequired);
    private sealed record GoogleResponse(bool ConsentRequired, WorkoutTracker.Api.Controllers.SessionResponse? Session);
}

internal sealed class FakeGoogleVerifier : IGoogleTokenVerifier
{
    public Task<GoogleIdentity?> VerifyAsync(string token, string nonce, CancellationToken cancellationToken) =>
        Task.FromResult<GoogleIdentity?>(string.IsNullOrEmpty(nonce) ? null : token switch
        {
            "new" => new GoogleIdentity("new-subject", "new@example.test", "New User"),
            "existing" => new GoogleIdentity("other-subject", "existing@example.test", "Existing User"),
            _ => null
        });
}

internal sealed class RealAuthenticationFactory(string connectionString, bool allowUnverifiedEmail) : WebApplicationFactory<Program>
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
        builder.UseSetting("Cors:AllowedOrigins:0", "http://localhost:4200");
        builder.UseSetting("Legal:TermsVersion", "test");
        builder.UseSetting("Legal:PrivacyPolicyVersion", "test");
        builder.UseSetting("Authentication:AllowUnverifiedEmail", allowUnverifiedEmail.ToString());
    }
}

public sealed class ApiApplicationFactory : WebApplicationFactory<Program>
{
    public static AccountRecord Account { get; } = new(
        Guid.NewGuid(), "Ada", "ada@example.test", true, true, DateTimeOffset.UtcNow, null);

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
            services.RemoveAll<IAuthenticationUseCases>();
            services.AddSingleton<IAuthenticationUseCases, StubAuthenticationUseCases>();
            services.RemoveAll<IRefreshSessionService>();
            services.AddSingleton<IRefreshSessionService, StubRefreshSessionService>();
        });
    }
}

internal sealed class StubAuthenticationUseCases : IAuthenticationUseCases
{
    public Task<RegistrationResult> RegisterAsync(RegisterAccountCommand command, CancellationToken cancellationToken) =>
        Task.FromResult(new RegistrationResult(RegistrationStatus.Created, Array.Empty<string>()));
    public Task RequestEmailConfirmationAsync(string email, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task<bool> ConfirmEmailAsync(Guid userId, string token, CancellationToken cancellationToken) => Task.FromResult(true);
    public Task<AuthenticatedSession?> LoginAsync(string email, string password, string? userAgent, string? ipAddress, CancellationToken cancellationToken) => Task.FromResult<AuthenticatedSession?>(null);
    public Task<AuthenticatedSession?> RefreshAsync(string refreshToken, string? userAgent, string? ipAddress, CancellationToken cancellationToken) => Task.FromResult<AuthenticatedSession?>(null);
    public Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task<IdentityOperation> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken cancellationToken) => Task.FromResult(IdentityOperation.Success());
    public Task<AccountRecord?> GetCurrentAccountAsync(CancellationToken cancellationToken) => Task.FromResult<AccountRecord?>(ApiApplicationFactory.Account);
    public Task<IdentityOperation> UpdateCurrentNameAsync(string name, CancellationToken cancellationToken) => Task.FromResult(IdentityOperation.Success());
    public Task<IdentityOperation> ChangeCurrentPasswordAsync(string currentPassword, string newPassword, CancellationToken cancellationToken) => Task.FromResult(IdentityOperation.Success());
}

internal sealed class StubRefreshSessionService : IRefreshSessionService
{
    public Task<RefreshSessionGrant> CreateAsync(Guid userId, string? userAgent, string? ipAddress, CancellationToken cancellationToken) =>
        Task.FromResult(new RefreshSessionGrant(userId, Guid.NewGuid(), "test-refresh", DateTimeOffset.UtcNow.AddHours(2), DateTimeOffset.UtcNow.AddDays(30)));
    public Task<RefreshSessionGrant?> RotateAsync(string refreshToken, string? userAgent, string? ipAddress, CancellationToken cancellationToken) => Task.FromResult<RefreshSessionGrant?>(null);
    public Task RevokeAsync(string? refreshToken, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task RevokeAllAsync(Guid userId, Guid? exceptSessionId, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task<bool> TouchAsync(Guid sessionId, CancellationToken cancellationToken) => Task.FromResult(true);
}