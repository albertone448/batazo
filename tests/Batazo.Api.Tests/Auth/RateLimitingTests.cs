using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Batazo.Api.Tests.Infrastructure;

namespace Batazo.Api.Tests.Auth;

public sealed class RateLimitingTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Register_exceeding_ip_limit_returns_429_without_blocking_other_ips()
    {
        using var limitedClient = CreateClient();
        await AuthTestHelpers.RefreshCsrfTokenAsync(limitedClient);

        for (var i = 0; i < 5; i++)
        {
            var attempt = await limitedClient.PostAsJsonAsync("/api/auth/register", new
            {
                email = $"bad_{i}",
                username = "a",
                password = "1",
                confirmPassword = "2",
            });
            Assert.Equal(HttpStatusCode.BadRequest, attempt.StatusCode);
        }

        var rejected = await limitedClient.PostAsJsonAsync("/api/auth/register", new
        {
            email = "bad_5",
            username = "a",
            password = "1",
            confirmPassword = "2",
        });

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        Assert.True(rejected.Headers.Contains("Retry-After"));

        using var json = await JsonDocument.ParseAsync(await rejected.Content.ReadAsStreamAsync());
        Assert.Equal(429, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("rate-limit.exceeded", json.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("detail").GetString()));
        Assert.True(json.RootElement.TryGetProperty("traceId", out _));

        // Another IP must not be affected.
        using var otherClient = CreateClient();
        var otherUser = await AuthTestHelpers.RegisterAndSignInAsync(
            otherClient,
            email: "otraip@example.com",
            username: "otra_ip");
        Assert.Equal("otra_ip", otherUser.Username);
    }

    [Fact]
    public async Task ForgotPassword_exceeding_ip_limit_returns_429()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RefreshCsrfTokenAsync(client);

        for (var i = 0; i < 5; i++)
        {
            var ok = await client.PostAsJsonAsync("/api/auth/forgot-password", new
            {
                email = "nadie@example.com",
            });
            Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);
        }

        var rejected = await client.PostAsJsonAsync("/api/auth/forgot-password", new
        {
            email = "nadie@example.com",
        });

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }
}
