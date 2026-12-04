using WorkoutTracker.Application.Abstractions;

namespace WorkoutTracker.Api.Configuration;

public sealed class ConfiguredLegalPolicy(IConfiguration configuration) : ILegalPolicy
{
    public LegalPolicyVersions? CurrentVersions
    {
        get
        {
            var terms = configuration["Legal:TermsVersion"];
            var privacy = configuration["Legal:PrivacyPolicyVersion"];
            return string.IsNullOrWhiteSpace(terms) || string.IsNullOrWhiteSpace(privacy)
                ? null
                : new LegalPolicyVersions(terms, privacy);
        }
    }
}

public sealed class FrontendEmailLinkBuilder(IConfiguration configuration) : IEmailLinkBuilder
{
    private readonly string _baseUrl = (configuration["Frontend:BaseUrl"] ?? "http://localhost:4200").TrimEnd('/');

    public string BuildEmailConfirmationLink(Guid userId, string token) =>
        $"{_baseUrl}/confirmar-email?userId={userId:D}&token={Uri.EscapeDataString(token)}";

    public string BuildPasswordResetLink(string email, string token) =>
        $"{_baseUrl}/redefinir-senha?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
}