using Google.Apis.Auth;
using WorkoutTracker.Application.Features.Authentication;

namespace WorkoutTracker.Infrastructure.Authentication;

public sealed class GoogleTokenVerifier(GoogleAuthenticationOptions options) : IGoogleTokenVerifier
{
    public async Task<GoogleIdentity?> VerifyAsync(string token, string nonce, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.ClientId)) return null;
        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(token, new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = [options.ClientId]
            });
        }
        catch (InvalidJwtException)
        {
            return null;
        }

        if (!payload.EmailVerified || string.IsNullOrWhiteSpace(payload.Subject)
            || string.IsNullOrWhiteSpace(payload.Email) || payload.Email.Length > 256
            || string.IsNullOrWhiteSpace(payload.Name) || payload.Name.Length > 200
            || !string.Equals(payload.Nonce, nonce, StringComparison.Ordinal))
            return null;
        return new GoogleIdentity(payload.Subject, payload.Email, payload.Name);
    }
}

public sealed record GoogleAuthenticationOptions(string? ClientId);
