using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Infrastructure.Identity;

public sealed class IdentityUserAccountService(
    UserManager<WorkoutTrackerUser> userManager,
    SignInManager<WorkoutTrackerUser> signInManager,
    IClock clock) : IUserAccountService
{
    public async Task<CreateUserAccountResult> CreateAsync(CreateUserAccountCommand command, CancellationToken cancellationToken)
    {
        var profile = UserProfile.Create(Guid.NewGuid(), command.Name, command.TermsAcceptedAt);
        var user = new WorkoutTrackerUser
        {
            Id = profile.Id,
            UserName = command.Email.Trim(),
            Email = command.Email.Trim(),
            Name = profile.Name,
            CreatedAt = profile.CreatedAt,
            IsActive = true,
            TermsAcceptedAt = command.TermsAcceptedAt,
            TermsVersion = command.TermsVersion,
            PrivacyPolicyVersion = command.PrivacyPolicyVersion
        };

        var result = await userManager.CreateAsync(user, command.Password);
        var errors = result.Errors.Select(error => error.Code).ToArray();
        var duplicate = result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName");
        return new CreateUserAccountResult(result.Succeeded, duplicate, result.Succeeded ? ToAccount(user) : null, errors);
    }

    public async Task<AccountRecord?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        return user is null ? null : ToAccount(user);
    }

    public async Task<AccountRecord?> FindByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        return user is null ? null : ToAccount(user);
    }

    public async Task<bool> CheckPasswordAsync(Guid userId, string password, CancellationToken cancellationToken)
    {
        var user = await userManager.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null)
        {
            return false;
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        return result.Succeeded;
    }

    public async Task<string?> GenerateEmailConfirmationTokenAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        return user is null || user.EmailConfirmed
            ? null
            : await userManager.GenerateEmailConfirmationTokenAsync(user);
    }

    public async Task<IdentityOperation> ConfirmEmailAsync(Guid userId, string token, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || user.EmailConfirmed)
        {
            return IdentityOperation.Failure("InvalidOrUsedToken");
        }

        var result = await userManager.ConfirmEmailAsync(user, token);
        if (result.Succeeded)
        {
            await userManager.UpdateSecurityStampAsync(user);
        }

        return ToOperation(result);
    }

    public async Task<string?> GeneratePasswordResetTokenAsync(string email, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        return user is null || !user.IsActive || !await userManager.HasPasswordAsync(user)
            ? null : await userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<IdentityOperation> ResetPasswordAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null || !user.IsActive || !await userManager.HasPasswordAsync(user))
        {
            return IdentityOperation.Failure("InvalidOrExpiredToken");
        }

        return ToOperation(await userManager.ResetPasswordAsync(user, token, newPassword));
    }

    public async Task<IdentityOperation> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await userManager.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return IdentityOperation.Failure("UserNotFound");
        }

        return ToOperation(await userManager.ChangePasswordAsync(user, currentPassword, newPassword));
    }

    public async Task<IdentityOperation> UpdateNameAsync(Guid userId, string name, CancellationToken cancellationToken)
    {
        var user = await userManager.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return IdentityOperation.Failure("UserNotFound");
        }

        var profile = UserProfile.Create(user.Id, user.Name, user.CreatedAt);
        profile.UpdateName(name, clock.UtcNow);
        user.Name = profile.Name;
        user.UpdatedAt = profile.UpdatedAt;
        return ToOperation(await userManager.UpdateAsync(user));
    }

    private static AccountRecord ToAccount(WorkoutTrackerUser user) => new(
        user.Id,
        user.Name,
        user.Email ?? string.Empty,
        user.EmailConfirmed,
        user.IsActive,
        user.CreatedAt,
        user.UpdatedAt);

    private static IdentityOperation ToOperation(IdentityResult result) => new(
        result.Succeeded,
        result.Errors.Select(error => error.Code).ToArray());
}