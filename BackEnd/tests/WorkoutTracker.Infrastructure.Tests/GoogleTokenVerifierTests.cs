using WorkoutTracker.Infrastructure.Authentication;

namespace WorkoutTracker.Infrastructure.Tests;

public sealed class GoogleTokenVerifierTests
{
    [Fact]
    public async Task InvalidCredential_IsRejected()
    {
        var verifier = new GoogleTokenVerifier(new GoogleAuthenticationOptions("client-id"));

        var identity = await verifier.VerifyAsync("invalid-token", "nonce", CancellationToken.None);

        Assert.Null(identity);
    }
}
