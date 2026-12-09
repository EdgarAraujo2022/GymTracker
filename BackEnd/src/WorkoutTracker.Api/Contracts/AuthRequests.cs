using System.ComponentModel.DataAnnotations;

namespace WorkoutTracker.Api.Contracts;

public sealed class RegisterRequest
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string Name { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, MinLength(8)]
    public string Password { get; init; } = string.Empty;

    [Range(typeof(bool), "true", "true")]
    public bool TermsAccepted { get; init; }

    [Required, StringLength(64, MinimumLength = 1)]
    public string TermsVersion { get; init; } = string.Empty;

    [Required, StringLength(64, MinimumLength = 1)]
    public string PrivacyPolicyVersion { get; init; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}

/// <summary>Credencial Google e aceite legal para uma conta nova.</summary>
public sealed record GoogleLoginRequest
{
    [Required, StringLength(8192, MinimumLength = 1)]
    public string Credential { get; init; } = string.Empty;
    public bool TermsAccepted { get; init; }
    [StringLength(64)]
    public string? TermsVersion { get; init; }
    [StringLength(64)]
    public string? PrivacyPolicyVersion { get; init; }
}

public sealed class EmailRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;
}

public sealed class ConfirmEmailRequest
{
    [Required]
    public Guid UserId { get; init; }

    [Required, StringLength(4096, MinimumLength = 1)]
    public string Token { get; init; } = string.Empty;
}

public sealed class ResetPasswordRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(4096, MinimumLength = 1)]
    public string Token { get; init; } = string.Empty;

    [Required, MinLength(8)]
    public string NewPassword { get; init; } = string.Empty;
}

public sealed class UpdateNameRequest
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string Name { get; init; } = string.Empty;
}

public sealed class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required, MinLength(8)]
    public string NewPassword { get; init; } = string.Empty;
}