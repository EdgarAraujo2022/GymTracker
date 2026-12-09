using WorkoutTracker.Application.Abstractions;

namespace WorkoutTracker.Application.Features.Authentication;

public interface IGoogleTokenVerifier
{
    Task<GoogleIdentity?> VerifyAsync(string token, string nonce, CancellationToken cancellationToken);
}

public sealed record GoogleIdentity(string Subject, string Email, string Name);

public interface IGoogleAccountStore
{
    Task<AccountRecord?> FindBySubjectAsync(string subject, CancellationToken cancellationToken);
    Task<CreateUserAccountResult> CreateAsync(GoogleIdentity identity, DateTimeOffset acceptedAt, LegalPolicyVersions versions, CancellationToken cancellationToken);
}

public enum GoogleLoginStatus { Authenticated, ConsentRequired, InvalidConsent, ExistingEmail, InvalidCredential, Unavailable }

public sealed record GoogleLoginResult(GoogleLoginStatus Status, AuthenticatedSession? Session = null);

public interface IGoogleAuthentication
{
    Task<GoogleLoginResult> LoginAsync(string credential, string nonce, bool termsAccepted, string? termsVersion, string? privacyVersion, string? userAgent, string? ipAddress, CancellationToken cancellationToken);
}

public sealed class GoogleAuthentication(
    IGoogleTokenVerifier verifier,
    IGoogleAccountStore googleAccounts,
    IUserAccountService accounts,
    IRefreshSessionService sessions,
    ITokenIssuer tokenIssuer,
    ILegalPolicy legalPolicy,
    IClock clock) : IGoogleAuthentication
{
    public async Task<GoogleLoginResult> LoginAsync(
        string credential, string nonce, bool termsAccepted, string? termsVersion, string? privacyVersion,
        string? userAgent, string? ipAddress, CancellationToken cancellationToken)
    {
        var identity = await verifier.VerifyAsync(credential, nonce, cancellationToken);
        if (identity is null) return new(GoogleLoginStatus.InvalidCredential);

        var account = await googleAccounts.FindBySubjectAsync(identity.Subject, cancellationToken);
        if (account is null)
        {
            if (await accounts.FindByEmailAsync(identity.Email, cancellationToken) is not null)
                return new(GoogleLoginStatus.ExistingEmail);
            var versions = legalPolicy.CurrentVersions;
            if (versions is null) return new(GoogleLoginStatus.Unavailable);
            if (!termsAccepted) return new(GoogleLoginStatus.ConsentRequired);
            if (!string.Equals(versions.Terms, termsVersion, StringComparison.Ordinal)
                || !string.Equals(versions.PrivacyPolicy, privacyVersion, StringComparison.Ordinal))
                return new(GoogleLoginStatus.InvalidConsent);

            var created = await googleAccounts.CreateAsync(identity, clock.UtcNow, versions, cancellationToken);
            if (created.EmailAlreadyExists) return new(GoogleLoginStatus.ExistingEmail);
            if (!created.Succeeded || created.Account is null)
                throw new InvalidOperationException($"Não foi possível criar conta Google: {string.Join(", ", created.Errors)}");
            account = created.Account;
        }

        if (!account.IsActive) return new(GoogleLoginStatus.InvalidCredential);
        var refresh = await sessions.CreateAsync(account.Id, userAgent, ipAddress, cancellationToken);
        return new(GoogleLoginStatus.Authenticated, new AuthenticatedSession(account, tokenIssuer.Issue(account, refresh.SessionId), refresh));
    }
}
