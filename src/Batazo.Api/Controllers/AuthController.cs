using Batazo.Api.Contracts.Auth;
using Batazo.Infrastructure.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Batazo.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet("csrf")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public ActionResult<CsrfTokenResponse> Csrf()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return new CsrfTokenResponse(tokens.RequestToken!);
    }
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var user = new ApplicationUser
        {
            UserName = request.Username,
            Email = request.Email,
        };

        var result = await userManager.CreateAsync(user, request.Password);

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
}
