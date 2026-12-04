using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Authentication;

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