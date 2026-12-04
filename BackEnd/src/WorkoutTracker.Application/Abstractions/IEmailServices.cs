namespace WorkoutTracker.Application.Abstractions;

public interface IEmailSender
{
    bool IsAvailable { get; }
    Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken);
}

public interface IEmailLinkBuilder
{
    string BuildEmailConfirmationLink(Guid userId, string token);
    string BuildPasswordResetLink(string email, string token);
}

public interface ILegalPolicy
{
    LegalPolicyVersions? CurrentVersions { get; }
}

public sealed record LegalPolicyVersions(string Terms, string PrivacyPolicy);