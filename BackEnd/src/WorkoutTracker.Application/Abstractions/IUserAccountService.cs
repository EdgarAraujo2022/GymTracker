namespace WorkoutTracker.Application.Abstractions;

public interface IUserAccountService
{
    Task<CreateUserAccountResult> CreateAsync(CreateUserAccountCommand command, CancellationToken cancellationToken);
    Task<AccountRecord?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task<AccountRecord?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> CheckPasswordAsync(Guid userId, string password, CancellationToken cancellationToken);
    Task<string?> GenerateEmailConfirmationTokenAsync(Guid userId, CancellationToken cancellationToken);
    Task<IdentityOperation> ConfirmEmailAsync(Guid userId, string token, CancellationToken cancellationToken);
    Task<string?> GeneratePasswordResetTokenAsync(string email, CancellationToken cancellationToken);
    Task<IdentityOperation> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken cancellationToken);
    Task<IdentityOperation> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken);
    Task<IdentityOperation> UpdateNameAsync(Guid userId, string name, CancellationToken cancellationToken);
}

public sealed record CreateUserAccountCommand(
    string Name,
    string Email,
    string Password,
    DateTimeOffset TermsAcceptedAt,
    string TermsVersion,
    string PrivacyPolicyVersion);

public sealed record CreateUserAccountResult(
    bool Succeeded,
    bool EmailAlreadyExists,
    AccountRecord? Account,
    IReadOnlyList<string> Errors);

public sealed record AccountRecord(
    Guid Id,
    string Name,
    string Email,
    bool EmailConfirmed,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record IdentityOperation(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static IdentityOperation Success() => new(true, Array.Empty<string>());
    public static IdentityOperation Failure(params string[] errors) => new(false, errors);
}