using Microsoft.AspNetCore.Identity;

namespace WorkoutTracker.Infrastructure.Identity;

public sealed class WorkoutTrackerUser : IdentityUser<Guid>
{
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset TermsAcceptedAt { get; set; }
    public string TermsVersion { get; set; } = string.Empty;
    public string PrivacyPolicyVersion { get; set; } = string.Empty;
}