using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Authentication;

namespace WorkoutTracker.Application.Tests;

public sealed class AuthenticationServiceTests
{
    [Fact]
    public async Task RegisterAsync_RejectsConsentForOutdatedVersions()
    {
        var fixture = new Fixture();

        var result = await fixture.Service.RegisterAsync(
            new RegisterAccountCommand("Ada", "ada@example.test", "long-enough", true, "old", "privacy-1"),
            CancellationToken.None);

        Assert.Equal(RegistrationStatus.InvalidConsent, result.Status);
        Assert.Equal(0, fixture.Accounts.CreateCount);
    }

    [Fact]
    public async Task LoginAsync_RejectsUnconfirmedAccount()
    {
        var fixture = new Fixture();
        fixture.Accounts.Account = fixture.Accounts.Account with { EmailConfirmed = false };

        var result = await fixture.Service.LoginAsync("ada@example.test", "correct-password", null, null, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(0, fixture.Sessions.CreateCount);
    }

    [Fact]
    public async Task LoginAsync_CreatesSessionForConfirmedAccount()
    {
        var fixture = new Fixture();

        var result = await fixture.Service.LoginAsync("ada@example.test", "correct-password", "test-agent", "127.0.0.1", CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(fixture.Accounts.Account.Id, result.Account.Id);
        Assert.Equal("access-token", result.AccessToken.Value);
        Assert.Equal(1, fixture.Sessions.CreateCount);
    }

    [Fact]
    public async Task RegisterAsync_CreatesAccountAndSendsConfirmation()
    {
        var fixture = new Fixture();

        var result = await fixture.Service.RegisterAsync(
            new RegisterAccountCommand("Ada", "ada@example.test", "long-enough", true, "terms-1", "privacy-1"),
            CancellationToken.None);

        Assert.Equal(RegistrationStatus.Created, result.Status);
        Assert.True(result.EmailConfirmationRequired);
        Assert.Equal(1, fixture.Accounts.CreateCount);
        Assert.Equal(1, fixture.EmailSender.SendCount);
    }

    [Fact]
    public async Task RegisterAsync_RejectsDuplicateEmail()
    {
        var fixture = new Fixture();
        fixture.Accounts.EmailAlreadyExists = true;

        var result = await fixture.Service.RegisterAsync(
            new RegisterAccountCommand("Ada", "ada@example.test", "long-enough", true, "terms-1", "privacy-1"),
            CancellationToken.None);

        Assert.Equal(RegistrationStatus.EmailAlreadyExists, result.Status);
        Assert.Equal(0, fixture.EmailSender.SendCount);
    }

    [Fact]
    public async Task RegisterAsync_DoesNotCreateAccountWhenEmailDeliveryIsUnavailable()
    {
        var fixture = new Fixture();
        fixture.EmailSender.IsAvailable = false;

        var result = await fixture.Service.RegisterAsync(
            new RegisterAccountCommand("Ada", "ada@example.test", "long-enough", true, "terms-1", "privacy-1"),
            CancellationToken.None);

        Assert.Equal(RegistrationStatus.EmailDeliveryUnavailable, result.Status);
        Assert.Equal(0, fixture.Accounts.CreateCount);
    }

    [Fact]
    public async Task UnverifiedMode_RegistersAndLogsInWithoutSendingEmail()
    {
        var fixture = new Fixture(allowUnverifiedEmail: true);
        fixture.EmailSender.IsAvailable = false;
        fixture.Accounts.Account = fixture.Accounts.Account with { EmailConfirmed = false };
        var result = await fixture.Service.RegisterAsync(
            new RegisterAccountCommand("Ada", "ada@example.test", "long-enough", true, "terms-1", "privacy-1"),
            CancellationToken.None);
        var session = await fixture.Service.LoginAsync("ada@example.test", "correct-password", null, null, CancellationToken.None);

        Assert.Equal(RegistrationStatus.Created, result.Status);
        Assert.False(result.EmailConfirmationRequired);
        Assert.False(fixture.Accounts.Account.EmailConfirmed);
        Assert.Equal(0, fixture.EmailSender.SendCount);
        Assert.NotNull(session);
    }

    [Fact]
    public async Task PasswordReset_RejectsUnconfirmedAccounts()
    {
        var fixture = new Fixture();
        fixture.Accounts.Account = fixture.Accounts.Account with { EmailConfirmed = false };

        await fixture.Service.RequestPasswordResetAsync("ada@example.test", CancellationToken.None);
        var result = await fixture.Service.ResetPasswordAsync("ada@example.test", "token", "new-password", CancellationToken.None);

        Assert.Equal(0, fixture.EmailSender.SendCount);
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task GoogleLogin_DoesNotCreateAccountWithoutCurrentConsent()
    {
        var fixture = new Fixture();
        fixture.Accounts.EmailLookupEnabled = false;
        var googleAccounts = new FakeGoogleAccounts();
        var service = fixture.GoogleService(new FakeGoogleVerifier(), googleAccounts);

        var noConsent = await service.LoginAsync("token", "nonce", false, null, null, null, null, CancellationToken.None);
        var oldConsent = await service.LoginAsync("token", "nonce", true, "old", "privacy-1", null, null, CancellationToken.None);
        var accepted = await service.LoginAsync("token", "nonce", true, "terms-1", "privacy-1", null, null, CancellationToken.None);

        Assert.Equal(GoogleLoginStatus.ConsentRequired, noConsent.Status);
        Assert.Equal(GoogleLoginStatus.InvalidConsent, oldConsent.Status);
        Assert.Equal(GoogleLoginStatus.Authenticated, accepted.Status);
        Assert.Equal(1, googleAccounts.CreateCount);
        Assert.Equal(1, fixture.Sessions.CreateCount);
    }

    [Fact]
    public async Task GoogleLogin_RejectsInvalidCredentialAndExistingEmailButAllowsKnownSubject()
    {
        var fixture = new Fixture();
        var googleAccounts = new FakeGoogleAccounts();
        var verifier = new FakeGoogleVerifier();
        var service = fixture.GoogleService(verifier, googleAccounts);
        verifier.Valid = false;
        Assert.Equal(GoogleLoginStatus.InvalidCredential,
            (await service.LoginAsync("invalid", "nonce", false, null, null, null, null, CancellationToken.None)).Status);
        verifier.Valid = true;
        Assert.Equal(GoogleLoginStatus.ExistingEmail,
            (await service.LoginAsync("token", "nonce", true, "terms-1", "privacy-1", null, null, CancellationToken.None)).Status);
        googleAccounts.Account = fixture.Accounts.Account;
        Assert.Equal(GoogleLoginStatus.Authenticated,
            (await service.LoginAsync("token", "nonce", false, null, null, null, null, CancellationToken.None)).Status);
        googleAccounts.Account = googleAccounts.Account with { IsActive = false };
        Assert.Equal(GoogleLoginStatus.InvalidCredential,
            (await service.LoginAsync("token", "nonce", false, null, null, null, null, CancellationToken.None)).Status);
        Assert.Equal(0, googleAccounts.CreateCount);
        Assert.Equal(1, fixture.Sessions.CreateCount);
    }

    private sealed class Fixture
    {
        public FakeAccounts Accounts { get; } = new();
        public FakeSessions Sessions { get; } = new();
        public FakeEmailSender EmailSender { get; } = new();
        public AuthenticationService Service { get; }

        public Fixture(bool allowUnverifiedEmail = false)
        {
            Service = new AuthenticationService(
                Accounts,
                Sessions,
                new FakeTokenIssuer(),
                EmailSender,
                new FakeEmailLinks(),
                new FakeLegalPolicy(),
                new FakeCurrentUser(),
                new FakeClock(),
                new AuthenticationPolicy(allowUnverifiedEmail));
        }

        public GoogleAuthentication GoogleService(FakeGoogleVerifier verifier, FakeGoogleAccounts accounts) => new(
            verifier, accounts, Accounts, Sessions, new FakeTokenIssuer(), new FakeLegalPolicy(), new FakeClock());
    }

    private sealed class FakeAccounts : IUserAccountService
    {
        public AccountRecord Account { get; set; } = new(Guid.NewGuid(), "Ada", "ada@example.test", true, true, DateTimeOffset.UtcNow, null);
        public int CreateCount { get; private set; }
        public bool EmailAlreadyExists { get; set; }
        public bool EmailLookupEnabled { get; set; } = true;

        public Task<CreateUserAccountResult> CreateAsync(CreateUserAccountCommand command, CancellationToken cancellationToken)
        {
            CreateCount++;
            return Task.FromResult(new CreateUserAccountResult(!EmailAlreadyExists, EmailAlreadyExists, EmailAlreadyExists ? null : Account, Array.Empty<string>()));
        }

        public Task<AccountRecord?> FindByEmailAsync(string email, CancellationToken cancellationToken) => Task.FromResult(EmailLookupEnabled ? Account : null);
        public Task<AccountRecord?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult<AccountRecord?>(Account);
        public Task<bool> CheckPasswordAsync(Guid userId, string password, CancellationToken cancellationToken) => Task.FromResult(password == "correct-password");
        public Task<string?> GenerateEmailConfirmationTokenAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult<string?>("confirmation-token");
        public Task<IdentityOperation> ConfirmEmailAsync(Guid userId, string token, CancellationToken cancellationToken) => Task.FromResult(IdentityOperation.Success());
        public Task<string?> GeneratePasswordResetTokenAsync(string email, CancellationToken cancellationToken) => Task.FromResult<string?>("reset-token");
        public Task<IdentityOperation> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken cancellationToken) => Task.FromResult(IdentityOperation.Success());
        public Task<IdentityOperation> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken) => Task.FromResult(IdentityOperation.Success());
        public Task<IdentityOperation> UpdateNameAsync(Guid userId, string name, CancellationToken cancellationToken) => Task.FromResult(IdentityOperation.Success());
    }

    private sealed class FakeGoogleVerifier : IGoogleTokenVerifier
    {
        public bool Valid { get; set; } = true;
        public Task<GoogleIdentity?> VerifyAsync(string token, string nonce, CancellationToken cancellationToken) =>
            Task.FromResult<GoogleIdentity?>(Valid ? new GoogleIdentity("subject", "ada@example.test", "Ada") : null);
    }

    private sealed class FakeGoogleAccounts : IGoogleAccountStore
    {
        public AccountRecord? Account { get; set; }
        public int CreateCount { get; private set; }
        public Task<AccountRecord?> FindBySubjectAsync(string subject, CancellationToken cancellationToken) => Task.FromResult(Account);
        public Task<CreateUserAccountResult> CreateAsync(GoogleIdentity identity, DateTimeOffset acceptedAt, LegalPolicyVersions versions, CancellationToken cancellationToken)
        {
            CreateCount++;
            Account = new AccountRecord(Guid.NewGuid(), identity.Name, identity.Email, true, true, acceptedAt, null);
            return Task.FromResult(new CreateUserAccountResult(true, false, Account, Array.Empty<string>()));
        }
    }

    private sealed class FakeSessions : IRefreshSessionService
    {
        public int CreateCount { get; private set; }

        public Task<RefreshSessionGrant> CreateAsync(Guid userId, string? userAgent, string? ipAddress, CancellationToken cancellationToken)
        {
            CreateCount++;
            return Task.FromResult(new RefreshSessionGrant(userId, Guid.NewGuid(), "refresh-token", DateTimeOffset.UtcNow.AddHours(2), DateTimeOffset.UtcNow.AddDays(30)));
        }

        public Task<RefreshSessionGrant?> RotateAsync(string refreshToken, string? userAgent, string? ipAddress, CancellationToken cancellationToken) => Task.FromResult<RefreshSessionGrant?>(null);
        public Task RevokeAsync(string? refreshToken, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task RevokeAllAsync(Guid userId, Guid? exceptSessionId, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<bool> TouchAsync(Guid sessionId, CancellationToken cancellationToken) => Task.FromResult(true);
    }

    private sealed class FakeTokenIssuer : ITokenIssuer
    {
        public AccessToken Issue(AccountRecord account, Guid sessionId) => new("access-token", DateTimeOffset.UtcNow.AddMinutes(15));
    }

    private sealed class FakeEmailSender : IEmailSender
    {
        public bool IsAvailable { get; set; } = true;
        public int SendCount { get; private set; }

        public Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
        {
            SendCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeEmailLinks : IEmailLinkBuilder
    {
        public string BuildEmailConfirmationLink(Guid userId, string token) => "https://example.test/confirm";
        public string BuildPasswordResetLink(string email, string token) => "https://example.test/reset";
    }

    private sealed class FakeLegalPolicy : ILegalPolicy
    {
        public LegalPolicyVersions? CurrentVersions { get; } = new("terms-1", "privacy-1");
    }

    private sealed class FakeCurrentUser : ICurrentUser
    {
        public Guid? UserId => null;
        public Guid? SessionId => null;
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}