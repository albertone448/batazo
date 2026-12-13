using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Batazo.Api.Contracts.Auth;
using Batazo.Api.Tests.Infrastructure;

namespace Batazo.Api.Tests.Auth;

public sealed class AuthEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Register_valid_user_signs_in_and_returns_current_user()
    {
        using var client = CreateClient();

        var me = await AuthTestHelpers.RegisterAndSignInAsync(
            client,
            email: "ana@example.com",
            username: "ana_cr");

        Assert.Equal("ana_cr", me.Username);
        Assert.Equal("ana@example.com", me.Email);
        Assert.NotEqual(Guid.Empty, me.Id);
    }

    [Fact]
    public async Task Register_duplicate_username_returns_400_field_error()
    {
        using var firstClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(
            firstClient,
            email: "uno@example.com",
            username: "repetido");

        using var secondClient = CreateClient();
        await AuthTestHelpers.RefreshCsrfTokenAsync(secondClient);
        var response = await secondClient.PostAsJsonAsync("/api/auth/register", new
        {
            email = "dos@example.com",
            username = "REPETIDO",
            password = AuthTestHelpers.DefaultPassword,
            confirmPassword = AuthTestHelpers.DefaultPassword,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("username", out _));
    }

    [Fact]
    public async Task Me_without_session_returns_401_without_redirect()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Login_with_invalid_credentials_returns_generic_400()
    {
        using var client = CreateClient();

        var missingEmail = await AuthTestHelpers.LoginAsync(client, "noexiste@example.com", "Wrong123!");
        Assert.Equal(HttpStatusCode.BadRequest, missingEmail.StatusCode);

        await AuthTestHelpers.RegisterAndSignInAsync(client, "real@example.com", "real_user");
        await AuthTestHelpers.LogoutAsync(client);

        var wrongPassword = await AuthTestHelpers.LoginAsync(client, "real@example.com", "Wrong123!");
        Assert.Equal(HttpStatusCode.BadRequest, wrongPassword.StatusCode);

        using var missingDoc = await JsonDocument.ParseAsync(await missingEmail.Content.ReadAsStreamAsync());
        using var wrongDoc = await JsonDocument.ParseAsync(await wrongPassword.Content.ReadAsStreamAsync());

        var missingMsg = missingDoc.RootElement.GetProperty("errors").GetProperty("")[0].GetString();
        var wrongMsg = wrongDoc.RootElement.GetProperty("errors").GetProperty("")[0].GetString();

        Assert.Equal("Correo o contraseña incorrectos.", missingMsg);
        Assert.Equal(missingMsg, wrongMsg);
    }

    [Fact]
    public async Task Login_after_five_failed_attempts_returns_429()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "lock@example.com", "lock_user");
        await AuthTestHelpers.LogoutAsync(client);

        for (var i = 0; i < 4; i++)
        {
            var attempt = await AuthTestHelpers.LoginAsync(client, "lock@example.com", "Wrong123!");
            Assert.Equal(HttpStatusCode.BadRequest, attempt.StatusCode);
        }

        var lockedOut = await AuthTestHelpers.LoginAsync(client, "lock@example.com", "Wrong123!");
        Assert.Equal(HttpStatusCode.TooManyRequests, lockedOut.StatusCode);
    }

    [Fact]
    public async Task Logout_clears_session_cookie()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "sale@example.com", "sale_user");

        await AuthTestHelpers.LogoutAsync(client);

        var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Register_concurrent_duplicate_requests_never_return_500()
    {
        using var client1 = CreateClient();
        using var client2 = CreateClient();
        await AuthTestHelpers.RefreshCsrfTokenAsync(client1);
        await AuthTestHelpers.RefreshCsrfTokenAsync(client2);

        var payload = new
        {
            email = "carrera@example.com",
            username = "carrera_user",
            password = AuthTestHelpers.DefaultPassword,
            confirmPassword = AuthTestHelpers.DefaultPassword,
        };

        var responses = await Task.WhenAll(
            client1.PostAsJsonAsync("/api/auth/register", payload),
            client2.PostAsJsonAsync("/api/auth/register", payload));

        var statuses = responses.Select(r => r.StatusCode).OrderBy(s => (int)s).ToArray();
        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.BadRequest], statuses);
    }
}
