using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Batazo.Api.Tests.Infrastructure;

namespace Batazo.Api.Tests.Auth;

public sealed class CsrfProtectionTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Register_without_csrf_token_returns_400_problem_details()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "nocsrf@example.com",
            username = "no_csrf",
            password = AuthTestHelpers.DefaultPassword,
            confirmPassword = AuthTestHelpers.DefaultPassword,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(400, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("auth.invalid-csrf", json.RootElement.GetProperty("code").GetString());
        Assert.True(json.RootElement.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Login_with_invalid_csrf_token_returns_400()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RefreshCsrfTokenAsync(client);

        client.DefaultRequestHeaders.Remove(AuthTestHelpers.CsrfHeaderName);
        client.DefaultRequestHeaders.Add(AuthTestHelpers.CsrfHeaderName, "invalid-token");

        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "alguien@example.com",
            password = AuthTestHelpers.DefaultPassword,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Stale_anonymous_token_after_login_is_rejected_until_refreshed()
    {
        using var client = CreateClient();
        var anonymousToken = await AuthTestHelpers.RefreshCsrfTokenAsync(client);

        var register = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "cambio@example.com",
            username = "cambio_id",
            password = AuthTestHelpers.DefaultPassword,
            confirmPassword = AuthTestHelpers.DefaultPassword,
        });
        Assert.Equal(HttpStatusCode.NoContent, register.StatusCode);

        // Reuse the pre-login token now that the user is authenticated.
        client.DefaultRequestHeaders.Remove(AuthTestHelpers.CsrfHeaderName);
        client.DefaultRequestHeaders.Add(AuthTestHelpers.CsrfHeaderName, anonymousToken);

        var rejectedLogout = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.BadRequest, rejectedLogout.StatusCode);

        await AuthTestHelpers.RefreshCsrfTokenAsync(client);

        var acceptedLogout = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, acceptedLogout.StatusCode);
    }
}
