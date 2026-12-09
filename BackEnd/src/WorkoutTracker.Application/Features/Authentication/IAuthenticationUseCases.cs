using WorkoutTracker.Application.Abstractions;

namespace WorkoutTracker.Application.Features.Authentication;

public interface IAuthenticationUseCases
{
    Task<RegistrationResult> RegisterAsync(RegisterAccountCommand command, CancellationToken cancellationToken);
    Task RequestEmailConfirmationAsync(string email, CancellationToken cancellationToken);
    Task<bool> ConfirmEmailAsync(Guid userId, string token, CancellationToken cancellationToken);
    Task<AuthenticatedSession?> LoginAsync(string email, string password, string? userAgent, string? ipAddress, CancellationToken cancellationToken);
    Task<AuthenticatedSession?> RefreshAsync(string refreshToken, string? userAgent, string? ipAddress, CancellationToken cancellationToken);
    Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken);
    Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken);
    Task<IdentityOperation> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken cancellationToken);
    Task<AccountRecord?> GetCurrentAccountAsync(CancellationToken cancellationToken);
    Task<IdentityOperation> UpdateCurrentNameAsync(string name, CancellationToken cancellationToken);
    Task<IdentityOperation> ChangeCurrentPasswordAsync(string currentPassword, string newPassword, CancellationToken cancellationToken);
}

public sealed record RegisterAccountCommand(
    string Name,
    string Email,
    string Password,
    bool TermsAccepted,
    string TermsVersion,
    string PrivacyPolicyVersion);

public enum RegistrationStatus
{
    Created,
    EmailAlreadyExists,
    InvalidConsent,
    ConsentConfigurationMissing,
    EmailDeliveryUnavailable,
    ValidationFailed
}

public sealed record RegistrationResult(RegistrationStatus Status, IReadOnlyList<string> Errors, bool EmailConfirmationRequired = true);

public sealed record AuthenticatedSession(
    AccountRecord Account,
    AccessToken AccessToken,
    RefreshSessionGrant RefreshSession);