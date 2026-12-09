using Microsoft.AspNetCore.Identity;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Authentication;
using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Infrastructure.Identity;

public sealed class GoogleAccountStore(UserManager<WorkoutTrackerUser> userManager, WorkoutTrackerDbContext db) : IGoogleAccountStore
{
    private const string Provider = "Google";

    public async Task<AccountRecord?> FindBySubjectAsync(string subject, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByLoginAsync(Provider, subject);
        return user is null ? null : ToAccount(user);
    }

    public async Task<CreateUserAccountResult> CreateAsync(
        GoogleIdentity identity, DateTimeOffset acceptedAt, LegalPolicyVersions versions, CancellationToken cancellationToken)
    {
        var profile = UserProfile.Create(Guid.NewGuid(), identity.Name, acceptedAt);
        var user = new WorkoutTrackerUser
        {
            Id = profile.Id,
            UserName = identity.Email.Trim(),
            Email = identity.Email.Trim(),
            EmailConfirmed = true,
            Name = profile.Name,
            CreatedAt = acceptedAt,
            IsActive = true,
            TermsAcceptedAt = acceptedAt,
            TermsVersion = versions.Terms,
            PrivacyPolicyVersion = versions.PrivacyPolicy
        };
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var create = await userManager.CreateAsync(user);
        if (!create.Succeeded)
            return Result(create, null);
        var login = await userManager.AddLoginAsync(user, new UserLoginInfo(Provider, identity.Subject, Provider));
        if (!login.Succeeded)
            return Result(login, null);
        await transaction.CommitAsync(cancellationToken);
        return Result(login, ToAccount(user));
    }

    private static CreateUserAccountResult Result(IdentityResult result, AccountRecord? account) => new(
        result.Succeeded,
        result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"),
        account,
        result.Errors.Select(error => error.Code).ToArray());

    private static AccountRecord ToAccount(WorkoutTrackerUser user) => new(
        user.Id, user.Name, user.Email ?? string.Empty, user.EmailConfirmed, user.IsActive, user.CreatedAt, user.UpdatedAt);
}
