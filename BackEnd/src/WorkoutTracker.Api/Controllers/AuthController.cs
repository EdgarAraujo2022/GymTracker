using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using WorkoutTracker.Api.Contracts;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Authentication;
using WorkoutTracker.Infrastructure.Authentication;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAuthenticationUseCases authentication,
    ILegalPolicy legalPolicy,
    AuthenticationPolicy authenticationPolicy,
    IEmailSender emailSender,
    IGoogleAuthentication googleAuthentication,
    GoogleAuthenticationOptions googleOptions,
    IDataProtectionProvider dataProtection,
    IOptions<WorkoutTracker.Infrastructure.Authentication.SessionOptions> sessionOptions,
    IWebHostEnvironment environment) : ControllerBase
{
    private const string GoogleNonceCookie = "wt_google_nonce";

    [HttpGet("registration-policy")]
    [ProducesResponseType(typeof(RegistrationPolicyResponse), StatusCodes.Status200OK)]
    public IActionResult GetRegistrationPolicy() => legalPolicy.CurrentVersions is { } versions
        ? Ok(new RegistrationPolicyResponse(versions.Terms, versions.PrivacyPolicy, !authenticationPolicy.AllowUnverifiedEmail))
        : Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "As versões dos termos ainda não foram configuradas.");

    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await authentication.RegisterAsync(
            new RegisterAccountCommand(
                request.Name,
                request.Email,
                request.Password,
                request.TermsAccepted,
                request.TermsVersion,
                request.PrivacyPolicyVersion),
            cancellationToken);

        return result.Status switch
        {
            RegistrationStatus.Created => StatusCode(StatusCodes.Status201Created, new { emailConfirmationRequired = result.EmailConfirmationRequired }),
            RegistrationStatus.EmailAlreadyExists => Problem(statusCode: StatusCodes.Status409Conflict, title: "Este e-mail já possui uma conta."),
            RegistrationStatus.InvalidConsent => Problem(statusCode: StatusCodes.Status400BadRequest, title: "O aceite deve corresponder às versões atuais dos termos e da política."),
            RegistrationStatus.ConsentConfigurationMissing => Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "As versões dos termos ainda não foram configuradas."),
            RegistrationStatus.EmailDeliveryUnavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "O envio de e-mail não está configurado neste ambiente."),
            _ => IdentityFailure(result.Errors)
        };
    }

    [HttpPost("email-confirmation")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> RequestEmailConfirmation(EmailRequest request, CancellationToken cancellationToken)
    {
        if (authenticationPolicy.AllowUnverifiedEmail || !emailSender.IsAvailable)
        {
            return EmailUnavailable();
        }
        await authentication.RequestEmailConfirmationAsync(request.Email, cancellationToken);
        return Accepted(new { message = "Se a conta puder receber confirmação, enviaremos um link." });
    }

    [HttpPost("email-confirmation/resend")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public Task<IActionResult> ResendEmailConfirmation(EmailRequest request, CancellationToken cancellationToken) =>
        RequestEmailConfirmation(request, cancellationToken);

    [HttpPost("email-confirmation/confirm")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        var confirmed = await authentication.ConfirmEmailAsync(request.UserId, request.Token, cancellationToken);
        return confirmed ? NoContent() : Problem(statusCode: StatusCodes.Status400BadRequest, title: "O token é inválido, expirou ou já foi utilizado.");
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(SessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var session = await authentication.LoginAsync(
            request.Email,
            request.Password,
            Request.Headers.UserAgent.ToString(),
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            cancellationToken);
        if (session is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Credenciais inválidas.");
        }

        SetRefreshCookie(session.RefreshSession.RefreshToken, session.RefreshSession.AbsoluteExpiresAt);
        return Ok(ToResponse(session));
    }

    [HttpGet("google/challenge")]
    [EnableRateLimiting("auth")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(GoogleChallengeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public IActionResult GoogleChallenge()
    {
        if (string.IsNullOrWhiteSpace(googleOptions.ClientId))
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "O acesso com Google não está configurado.");
        var nonce = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var protectedNonce = dataProtection.CreateProtector("WorkoutTracker.GoogleNonce").ToTimeLimitedDataProtector()
            .Protect(nonce, TimeSpan.FromMinutes(10));
        Response.Cookies.Append(GoogleNonceCookie, protectedNonce, GoogleCookieOptions());
        return Ok(new GoogleChallengeResponse(googleOptions.ClientId, nonce));
    }

    [HttpPost("google")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(GoogleLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GoogleLogin(GoogleLoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(googleOptions.ClientId))
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "O acesso com Google não está configurado.");
        var protectedNonce = Request.Cookies[GoogleNonceCookie];
        if (string.IsNullOrEmpty(protectedNonce))
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "A tentativa de acesso expirou. Tente novamente.");
        string nonce;
        try
        {
            nonce = dataProtection.CreateProtector("WorkoutTracker.GoogleNonce").ToTimeLimitedDataProtector().Unprotect(protectedNonce);
        }
        catch (CryptographicException)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "A tentativa de acesso expirou. Tente novamente.");
        }

        var result = await googleAuthentication.LoginAsync(
            request.Credential, nonce, request.TermsAccepted, request.TermsVersion, request.PrivacyPolicyVersion,
            Request.Headers.UserAgent.ToString(), HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        if (result.Status != GoogleLoginStatus.ConsentRequired)
        {
            var cookieOptions = GoogleCookieOptions();
            cookieOptions.MaxAge = null;
            Response.Cookies.Delete(GoogleNonceCookie, cookieOptions);
        }
        if (result.Session is { } session)
        {
            SetRefreshCookie(session.RefreshSession.RefreshToken, session.RefreshSession.AbsoluteExpiresAt);
            return Ok(new GoogleLoginResponse(false, ToResponse(session)));
        }
        return result.Status switch
        {
            GoogleLoginStatus.ConsentRequired => Ok(new GoogleLoginResponse(true, null)),
            GoogleLoginStatus.ExistingEmail => Problem(statusCode: StatusCodes.Status409Conflict, title: "Este e-mail já possui uma conta. Entre com e-mail e senha."),
            GoogleLoginStatus.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "O cadastro está temporariamente indisponível."),
            GoogleLoginStatus.InvalidConsent => Problem(statusCode: StatusCodes.Status400BadRequest, title: "Os termos foram atualizados. Tente novamente."),
            _ => Problem(statusCode: StatusCodes.Status400BadRequest, title: "Não foi possível validar o acesso com Google. Tente novamente.")
        };
    }

    private CookieOptions GoogleCookieOptions() => new()
    {
        HttpOnly = true,
        Secure = !environment.IsDevelopment() || Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/api/auth/google",
        MaxAge = TimeSpan.FromMinutes(10),
        IsEssential = true
    };

    [HttpPost("refresh")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(SessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var rawToken = Request.Cookies[sessionOptions.Value.RefreshCookieName];
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "A sessão expirou.");
        }

        var session = await authentication.RefreshAsync(
            rawToken,
            Request.Headers.UserAgent.ToString(),
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            cancellationToken);
        if (session is null)
        {
            ClearRefreshCookie();
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "A sessão expirou ou foi revogada.");
        }

        SetRefreshCookie(session.RefreshSession.RefreshToken, session.RefreshSession.AbsoluteExpiresAt);
        return Ok(ToResponse(session));
    }

    [HttpPost("logout")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await authentication.LogoutAsync(Request.Cookies[sessionOptions.Value.RefreshCookieName], cancellationToken);
        ClearRefreshCookie();
        return NoContent();
    }

    [HttpPost("password/forgot")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> RequestPasswordReset(EmailRequest request, CancellationToken cancellationToken)
    {
        if (authenticationPolicy.AllowUnverifiedEmail || !emailSender.IsAvailable)
        {
            return EmailUnavailable();
        }
        await authentication.RequestPasswordResetAsync(request.Email, cancellationToken);
        return Accepted(new { message = "Se a conta existir, enviaremos instruções para redefinir a senha." });
    }

    [HttpPost("password/reset")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await authentication.ResetPasswordAsync(request.Email, request.Token, request.NewPassword, cancellationToken);
        return result.Succeeded ? NoContent() : IdentityFailure(result.Errors);
    }

    private SessionResponse ToResponse(AuthenticatedSession session) => new(
        session.AccessToken.Value,
        "Bearer",
        session.AccessToken.ExpiresAt,
        session.RefreshSession.IdleExpiresAt,
        new AuthenticatedUserResponse(session.Account.Id, session.Account.Name, session.Account.Email));

    private void SetRefreshCookie(string token, DateTimeOffset expiresAt)
    {
        Response.Cookies.Append(sessionOptions.Value.RefreshCookieName, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = !environment.IsDevelopment() || Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/api/auth",
            Expires = expiresAt,
            IsEssential = true
        });
    }

    private void ClearRefreshCookie() => Response.Cookies.Delete(sessionOptions.Value.RefreshCookieName, new CookieOptions
    {
        HttpOnly = true,
        Secure = !environment.IsDevelopment() || Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/api/auth",
        IsEssential = true
    });

    private IActionResult IdentityFailure(IReadOnlyList<string> errors) =>
        new BadRequestObjectResult(new ValidationProblemDetails(ToValidationErrors(errors)));

    private ObjectResult EmailUnavailable() => Problem(
        statusCode: StatusCodes.Status503ServiceUnavailable,
        title: "O envio de e-mail está temporariamente indisponível.");

    private static IDictionary<string, string[]> ToValidationErrors(IReadOnlyList<string> errors) =>
        new Dictionary<string, string[]>
        {
            ["identity"] = errors.Select(error => error switch
            {
                "PasswordTooShort" => "A senha deve conter pelo menos 8 caracteres.",
                "PasswordMismatch" => "A senha atual não confere.",
                "InvalidToken" => "O token é inválido ou expirou.",
                _ => "Não foi possível validar os dados informados."
            }).Distinct().ToArray()
        };
}

public sealed record SessionResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset AccessTokenExpiresAt,
    DateTimeOffset SessionIdleExpiresAt,
    AuthenticatedUserResponse User);

public sealed record AuthenticatedUserResponse(Guid Id, string Name, string Email);

/// <summary>Versões legais e necessidade de confirmar o endereço no cadastro.</summary>
public sealed record RegistrationPolicyResponse(string Terms, string PrivacyPolicy, bool EmailConfirmationRequired);

/// <summary>Dados temporários para iniciar a autenticação Google.</summary>
public sealed record GoogleChallengeResponse(string ClientId, string Nonce);

/// <summary>Informa se é necessário aceitar os termos ou apresenta a sessão autenticada.</summary>
public sealed record GoogleLoginResponse(bool ConsentRequired, SessionResponse? Session);