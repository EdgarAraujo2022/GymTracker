using WorkoutTracker.Application.Abstractions;

namespace WorkoutTracker.Application.Features.Authentication;

public sealed class AuthenticationService(
    IUserAccountService accounts,
    IRefreshSessionService sessions,
    ITokenIssuer tokenIssuer,
    IEmailSender emailSender,
    IEmailLinkBuilder emailLinks,
    ILegalPolicy legalPolicy,
    ICurrentUser currentUser,
    IClock clock,
    AuthenticationPolicy policy) : IAuthenticationUseCases
{
    public async Task<RegistrationResult> RegisterAsync(RegisterAccountCommand command, CancellationToken cancellationToken)
    {
        var versions = legalPolicy.CurrentVersions;
        if (versions is null)
        {
            return new RegistrationResult(RegistrationStatus.ConsentConfigurationMissing, Array.Empty<string>());
        }

        if (!policy.AllowUnverifiedEmail && !emailSender.IsAvailable)
        {
            return new RegistrationResult(RegistrationStatus.EmailDeliveryUnavailable, Array.Empty<string>());
        }

        if (!command.TermsAccepted
            || !string.Equals(command.TermsVersion, versions.Terms, StringComparison.Ordinal)
            || !string.Equals(command.PrivacyPolicyVersion, versions.PrivacyPolicy, StringComparison.Ordinal))
        {
            return new RegistrationResult(RegistrationStatus.InvalidConsent, Array.Empty<string>());
        }

        var createResult = await accounts.CreateAsync(
            new CreateUserAccountCommand(
                command.Name,
                command.Email,
                command.Password,
                clock.UtcNow,
                versions.Terms,
                versions.PrivacyPolicy),
            cancellationToken);

        if (createResult.EmailAlreadyExists)
        {
            return new RegistrationResult(RegistrationStatus.EmailAlreadyExists, Array.Empty<string>());
        }

        if (!createResult.Succeeded || createResult.Account is null)
        {
            return new RegistrationResult(RegistrationStatus.ValidationFailed, createResult.Errors);
        }

        if (!policy.AllowUnverifiedEmail)
        {
            var token = await accounts.GenerateEmailConfirmationTokenAsync(createResult.Account.Id, cancellationToken)
                ?? throw new InvalidOperationException("Não foi possível gerar o token de confirmação.");
            var link = emailLinks.BuildEmailConfirmationLink(createResult.Account.Id, token);
            await emailSender.SendAsync(
                createResult.Account.Email,
                "Confirme seu e-mail",
                $"Confirme seu endereço de e-mail acessando: {link}",
                cancellationToken);
        }

        return new RegistrationResult(RegistrationStatus.Created, Array.Empty<string>(), !policy.AllowUnverifiedEmail);
    }

    public async Task RequestEmailConfirmationAsync(string email, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByEmailAsync(email, cancellationToken);
        if (account is null || !account.IsActive || account.EmailConfirmed)
        {
            return;
        }

        var token = await accounts.GenerateEmailConfirmationTokenAsync(account.Id, cancellationToken);
        if (token is null)
        {
            return;
        }

        var link = emailLinks.BuildEmailConfirmationLink(account.Id, token);
        await emailSender.SendAsync(
            account.Email,
            "Confirme seu e-mail",
            $"Confirme seu endereço de e-mail acessando: {link}",
            cancellationToken);
    }

    public async Task<bool> ConfirmEmailAsync(Guid userId, string token, CancellationToken cancellationToken)
    {
        var result = await accounts.ConfirmEmailAsync(userId, token, cancellationToken);
        return result.Succeeded;
    }

    public async Task<AuthenticatedSession?> LoginAsync(
        string email,
        string password,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var account = await accounts.FindByEmailAsync(email, cancellationToken);
        if (account is null)
        {
            return null;
        }

        var passwordValid = await accounts.CheckPasswordAsync(account.Id, password, cancellationToken);
        if (!passwordValid || !account.IsActive || (!account.EmailConfirmed && !policy.AllowUnverifiedEmail))
        {
            return null;
        }

        var refreshSession = await sessions.CreateAsync(account.Id, userAgent, ipAddress, cancellationToken);
        return new AuthenticatedSession(account, tokenIssuer.Issue(account, refreshSession.SessionId), refreshSession);
    }

    public async Task<AuthenticatedSession?> RefreshAsync(
        string refreshToken,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var refreshSession = await sessions.RotateAsync(refreshToken, userAgent, ipAddress, cancellationToken);
        if (refreshSession is null)
        {
            return null;
        }

        var account = await accounts.FindByIdAsync(refreshSession.UserId, cancellationToken);
        if (account is null || !account.IsActive || (!account.EmailConfirmed && !policy.AllowUnverifiedEmail))
        {
            await sessions.RevokeSessionAsync(refreshSession.SessionId, cancellationToken);
            return null;
        }

        return new AuthenticatedSession(account, tokenIssuer.Issue(account, refreshSession.SessionId), refreshSession);
    }

    public Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken) =>
        sessions.RevokeAsync(refreshToken, cancellationToken);

    public async Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByEmailAsync(email, cancellationToken);
        if (account is null || !account.IsActive || !account.EmailConfirmed)
        {
            return;
        }

        var token = await accounts.GeneratePasswordResetTokenAsync(account.Email, cancellationToken);
        if (token is null)
        {
            return;
        }

        var link = emailLinks.BuildPasswordResetLink(account.Email, token);
        await emailSender.SendAsync(
            account.Email,
            "Redefina sua senha",
            $"Para definir uma nova senha, acesse: {link}",
            cancellationToken);
    }

    public async Task<IdentityOperation> ResetPasswordAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var existing = await accounts.FindByEmailAsync(email, cancellationToken);
        if (existing is null || !existing.IsActive || !existing.EmailConfirmed)
        {
            return IdentityOperation.Failure("InvalidToken");
        }
        var result = await accounts.ResetPasswordAsync(email, token, newPassword, cancellationToken);
        if (result.Succeeded)
        {
            var account = await accounts.FindByEmailAsync(email, cancellationToken);
            if (account is not null)
            {
                await sessions.RevokeAllAsync(account.Id, null, cancellationToken);
            }
        }

        return result;
    }

    public Task<AccountRecord?> GetCurrentAccountAsync(CancellationToken cancellationToken) =>
        currentUser.UserId is Guid userId
            ? accounts.FindByIdAsync(userId, cancellationToken)
            : Task.FromResult<AccountRecord?>(null);

    public async Task<IdentityOperation> UpdateCurrentNameAsync(string name, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not Guid userId)
        {
            return IdentityOperation.Failure("UserNotAuthenticated");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return IdentityOperation.Failure("NameRequired");
        }

        return await accounts.UpdateNameAsync(userId, name, cancellationToken);
    }

    public async Task<IdentityOperation> ChangeCurrentPasswordAsync(
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not Guid userId || currentUser.SessionId is not Guid sessionId)
        {
            return IdentityOperation.Failure("UserNotAuthenticated");
        }

        var result = await accounts.ChangePasswordAsync(userId, currentPassword, newPassword, cancellationToken);
        if (result.Succeeded)
        {
            await sessions.RevokeAllAsync(userId, sessionId, cancellationToken);
        }

        return result;
    }
}