using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Batazo.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Auth;

public sealed partial class PasswordResetTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [GeneratedRegex(@"https?://[^\s""<>]+/restablecer-contrasena\?[^\s""<>]+")]
    private static partial Regex ResetUrlRegex();

    [Fact]
    public async Task ForgotPassword_returns_same_204_for_existing_and_nonexistent_email()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "existe@example.com", "existe_user");
        await AuthTestHelpers.LogoutAsync(client);

        var existing = await client.PostAsJsonAsync("/api/auth/forgot-password", new
        {
            email = "existe@example.com",
        });
        var missing = await client.PostAsJsonAsync("/api/auth/forgot-password", new
        {
            email = "noexiste@example.com",
        });

        Assert.Equal(HttpStatusCode.NoContent, existing.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, missing.StatusCode);

        var sent = Assert.Single(Factory.EmailSender.SentMessages);
        Assert.Equal("existe@example.com", sent.To);
        Assert.Matches(ResetUrlRegex(), sent.TextBody);
    }

    [Fact]
    public async Task Old_password_keeps_working_until_reset_is_completed()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "mantiene@example.com", "mantiene_user");
        await AuthTestHelpers.LogoutAsync(client);

        var forgot = await client.PostAsJsonAsync("/api/auth/forgot-password", new
        {
            email = "mantiene@example.com",
        });
        Assert.Equal(HttpStatusCode.NoContent, forgot.StatusCode);

        var loginWithOld = await AuthTestHelpers.LoginAsync(
            client, "mantiene@example.com", AuthTestHelpers.DefaultPassword);
        Assert.Equal(HttpStatusCode.NoContent, loginWithOld.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_changes_password_is_single_use_and_closes_other_sessions()
    {
        using var otherSession = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(otherSession, "reset@example.com", "reset_user");

        using var anonClient = CreateClient();
        await AuthTestHelpers.RefreshCsrfTokenAsync(anonClient);

        var forgot = await anonClient.PostAsJsonAsync("/api/auth/forgot-password", new
        {
            email = "reset@example.com",
        });
        Assert.Equal(HttpStatusCode.NoContent, forgot.StatusCode);

        var sent = Assert.Single(Factory.EmailSender.SentMessages);
        var (email, token) = ExtractResetParams(sent.TextBody);

        const string newPassword = "NuevaClaveReset1!";
        var reset = await anonClient.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email,
            token,
            newPassword,
            confirmPassword = newPassword,
        });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        // SecurityStampValidator checks elapsed > ValidationInterval; advance the fake clock past 0.
        Factory.TimeProvider.Advance(TimeSpan.FromSeconds(1));

        // Other active session must be invalidated immediately.
        var otherMe = await otherSession.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, otherMe.StatusCode);

        // Reusing the same token must fail (single-use).
        var replay = await anonClient.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email,
            token,
            newPassword = "OtraClaveReset1!",
            confirmPassword = "OtraClaveReset1!",
        });
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);

        // Old password no longer works; new password does.
        var oldLogin = await AuthTestHelpers.LoginAsync(anonClient, "reset@example.com", AuthTestHelpers.DefaultPassword);
        Assert.Equal(HttpStatusCode.BadRequest, oldLogin.StatusCode);

        var newLogin = await AuthTestHelpers.LoginAsync(anonClient, "reset@example.com", newPassword);
        Assert.Equal(HttpStatusCode.NoContent, newLogin.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_rejects_expired_token()
    {
        // DataProtectorTokenProvider uses DateTimeOffset.UtcNow directly; override lifespan
        // to 1 ms on a scoped factory so the real expiration path runs deterministically.
        using var expiredFactory = Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.Configure<DataProtectionTokenProviderOptions>(options =>
                {
                    options.TokenLifespan = TimeSpan.FromMilliseconds(1);
                });
            });
        });

        using var client = expiredFactory.CreateClient(new()
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
        });

        await AuthTestHelpers.RegisterAndSignInAsync(client, "vencido@example.com", "vencido_user");
        await AuthTestHelpers.LogoutAsync(client);

        var forgot = await client.PostAsJsonAsync("/api/auth/forgot-password", new
        {
            email = "vencido@example.com",
        });
        Assert.Equal(HttpStatusCode.NoContent, forgot.StatusCode);

        var sent = Assert.Single(Factory.EmailSender.SentMessages);
        var (email, token) = ExtractResetParams(sent.TextBody);

        await Task.Delay(30);

        var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email,
            token,
            newPassword = "NuevaClaveVencida1!",
            confirmPassword = "NuevaClaveVencida1!",
        });
        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
    }

    private static (string Email, string Token) ExtractResetParams(string textBody)
    {
        var match = ResetUrlRegex().Match(textBody);
        Assert.True(match.Success, "Reset link was not found in email body.");

        var uri = new Uri(match.Value);
        var query = QueryHelpers.ParseQuery(uri.Query);

        var email = query["email"].ToString();
        var token = query["token"].ToString();

        Assert.False(string.IsNullOrWhiteSpace(email));
        Assert.False(string.IsNullOrWhiteSpace(token));
        return (email, token);
    }
}
