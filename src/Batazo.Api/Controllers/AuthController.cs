using System.Text;
using Batazo.Api.Configuration;
using Batazo.Api.Contracts.Auth;
using Batazo.Api.Security;
using Batazo.Domain.Notifications;
using Batazo.Infrastructure.Identity;
using Batazo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Batazo.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IAntiforgery antiforgery,
    IEmailSender emailSender,
    IOptions<AppOptions> appOptions) : ControllerBase
{
    [HttpGet("csrf")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public ActionResult<CsrfTokenResponse> Csrf()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return new CsrfTokenResponse(tokens.RequestToken!);
    }
    [HttpPost("register")]
    [EnableRateLimiting(RateLimitPolicies.AuthRegister)]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var user = new ApplicationUser
        {
            UserName = request.Username,
            Email = request.Email,
        };

        IdentityResult result;
        try
        {
            result = await userManager.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException ex) when (PostgresErrorHelper.IsUniqueViolation(ex))
        {
            // Two concurrent requests passed Identity's pre-check and hit the unique index in PostgreSQL.
            var field = PostgresErrorHelper.IsUniqueViolation(ex, "EmailIndex")
                ? "email"
                : PostgresErrorHelper.IsUniqueViolation(ex, "UserNameIndex")
                    ? "username"
                    : string.Empty;
            var message = field == "email"
                ? "Ya existe una cuenta con este correo."
                : "Ese nombre de usuario ya está en uso.";

            ModelState.AddModelError(field, message);
            return ValidationProblem(ModelState);
        }

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(FieldFor(error.Code), error.Description);
            }

            return ValidationProblem(ModelState);
        }

        await signInManager.SignInAsync(user, isPersistent: true);

        return NoContent();
    }

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.AuthLogin)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return InvalidCredentials();
        }

        var result = await signInManager.PasswordSignInAsync(
            user, request.Password, isPersistent: true, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return NoContent();
        }

        if (result.IsLockedOut)
        {
            return Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                detail: "Demasiados intentos fallidos. Inténtalo de nuevo en unos minutos.");
        }

        return InvalidCredentials();
    }

    // No [Authorize]: signing out without a session is already the desired state,
    // and a 401 here would read as "your session ended" in the frontend.
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserResponse>> Me()
    {
        var user = await userManager.GetUserAsync(User);

        // A valid cookie can outlive its user (deleted account).
        if (user is null)
        {
            return Unauthorized();
        }

        // Registration always sets both, so they are never null here.
        return new CurrentUserResponse(
            user.Id,
            user.UserName!,
            user.Email!,
            User.IsInRole(Roles.Admin));
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimitPolicies.AuthPasswordReset)]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is not null)
        {
            var rawToken = await userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));
            var baseUrl = appOptions.Value.PublicBaseUrl.TrimEnd('/');
            var resetUrl =
                $"{baseUrl}/restablecer-contrasena?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(encodedToken)}";

            var message = new EmailMessage(
                To: user.Email!,
                Subject: "Restablece tu contraseña en Batazo",
                HtmlBody: $"""
                    <p>Hola,</p>
                    <p>Recibimos una solicitud para restablecer la contraseña de tu cuenta en Batazo.</p>
                    <p><a href="{resetUrl}">Haz clic aquí para elegir una contraseña nueva</a></p>
                    <p>Este enlace vence en 30 minutos y sirve una sola vez. Si no lo solicitaste, puedes ignorar este correo.</p>
                    """,
                TextBody: $"""
                    Hola,

                    Recibimos una solicitud para restablecer la contraseña de tu cuenta en Batazo.
                    Abre este enlace para elegir una contraseña nueva (vence en 30 minutos y sirve una sola vez):

                    {resetUrl}

                    Si no lo solicitaste, puedes ignorar este correo.
                    """);

            try
            {
                await emailSender.SendAsync(message, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // SmtpEmailSender already logged the error without sensitive data.
                // Keep the response identical so delivery failures never leak internal details.
            }
        }

        return NoContent();
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimitPolicies.AuthPasswordReset)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null || !TryDecodeToken(request.Token, out var decodedToken))
        {
            return InvalidResetToken();
        }

        var result = await userManager.ResetPasswordAsync(user, decodedToken, request.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(ResetFieldFor(error.Code), error.Description);
            }

            return ValidationProblem(ModelState);
        }

        return NoContent();
    }

    // Identity reports errors by code, not by field. Unknown codes go under the
    // empty key, which the form shows as a general error.
    private static string FieldFor(string errorCode) => errorCode switch
    {
        nameof(IdentityErrorDescriber.DuplicateUserName)
            or nameof(IdentityErrorDescriber.InvalidUserName)
            or UsernameValidator.ErrorCode => "username",

        nameof(IdentityErrorDescriber.DuplicateEmail)
            or nameof(IdentityErrorDescriber.InvalidEmail) => "email",

        nameof(IdentityErrorDescriber.PasswordTooShort)
            or nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric)
            or nameof(IdentityErrorDescriber.PasswordRequiresDigit)
            or nameof(IdentityErrorDescriber.PasswordRequiresLower)
            or nameof(IdentityErrorDescriber.PasswordRequiresUpper)
            or nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars) => "password",

        _ => string.Empty,
    };

    // Same answer whether the email doesn't exist or the password is wrong,
    // so the response doesn't reveal which accounts exist.
    private IActionResult InvalidCredentials()
    {
        ModelState.AddModelError(string.Empty, "Correo o contraseña incorrectos.");
        return ValidationProblem(ModelState);
    }

    private IActionResult InvalidResetToken()
    {
        ModelState.AddModelError(
            string.Empty,
            "El enlace para restablecer la contraseña no es válido o ya venció.");
        return ValidationProblem(ModelState);
    }

    private static bool TryDecodeToken(string encodedToken, out string decodedToken)
    {
        try
        {
            var bytes = WebEncoders.Base64UrlDecode(encodedToken);
            decodedToken = Encoding.UTF8.GetString(bytes);
            return !string.IsNullOrEmpty(decodedToken);
        }
        catch (FormatException)
        {
            decodedToken = string.Empty;
            return false;
        }
    }

    private static string ResetFieldFor(string errorCode) => errorCode switch
    {
        nameof(IdentityErrorDescriber.PasswordTooShort)
            or nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric)
            or nameof(IdentityErrorDescriber.PasswordRequiresDigit)
            or nameof(IdentityErrorDescriber.PasswordRequiresLower)
            or nameof(IdentityErrorDescriber.PasswordRequiresUpper)
            or nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars) => "newPassword",

        _ => string.Empty,
    };
}
