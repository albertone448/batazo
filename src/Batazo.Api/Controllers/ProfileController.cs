using Batazo.Api.Contracts.Profile;
using Batazo.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Batazo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/profile")]
public sealed class ProfileController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : ControllerBase
{
    [HttpPut("username")]
    public async Task<IActionResult> UpdateUsername(UpdateUsernameRequest request)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        var result = await userManager.SetUserNameAsync(user, request.Username);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(UsernameFieldFor(error.Code), error.Description);
            }

            return ValidationProblem(ModelState);
        }

        await signInManager.RefreshSignInAsync(user);
        return NoContent();
    }

    [HttpPost("password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        var result = await userManager.ChangePasswordAsync(
            user, request.CurrentPassword, request.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(PasswordFieldFor(error.Code), error.Description);
            }

            return ValidationProblem(ModelState);
        }

        await signInManager.RefreshSignInAsync(user);
        return NoContent();
    }

    private static string UsernameFieldFor(string errorCode) => errorCode switch
    {
        nameof(IdentityErrorDescriber.DuplicateUserName)
            or nameof(IdentityErrorDescriber.InvalidUserName)
            or UsernameValidator.ErrorCode => "username",

        _ => string.Empty,
    };

    private static string PasswordFieldFor(string errorCode) => errorCode switch
    {
        nameof(IdentityErrorDescriber.PasswordMismatch) => "currentPassword",

        nameof(IdentityErrorDescriber.PasswordTooShort)
            or nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric)
            or nameof(IdentityErrorDescriber.PasswordRequiresDigit)
            or nameof(IdentityErrorDescriber.PasswordRequiresLower)
            or nameof(IdentityErrorDescriber.PasswordRequiresUpper)
            or nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars) => "newPassword",

        _ => string.Empty,
    };
}
