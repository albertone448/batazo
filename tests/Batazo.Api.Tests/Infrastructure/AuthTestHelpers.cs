using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Auth;

namespace Batazo.Api.Tests.Infrastructure;

public static class AuthTestHelpers
{
    public const string DefaultPassword = "Valida123!";
    public const string CsrfHeaderName = "X-CSRF-TOKEN";

    public static async Task<string> RefreshCsrfTokenAsync(HttpClient client)
    {
        var response = await client.GetFromJsonAsync<CsrfTokenResponse>("/api/auth/csrf");
        Assert.NotNull(response);
        Assert.False(string.IsNullOrWhiteSpace(response.Token));

        client.DefaultRequestHeaders.Remove(CsrfHeaderName);
        client.DefaultRequestHeaders.Add(CsrfHeaderName, response.Token);
        return response.Token;
    }

    public static async Task<CurrentUserResponse> RegisterAndSignInAsync(
        HttpClient client,
        string email = "usuario@example.com",
        string username = "usuario_1",
        string password = DefaultPassword)
    {
        await RefreshCsrfTokenAsync(client);

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            username,
            password,
            confirmPassword = password,
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Identity changed from anonymous to authenticated, so refresh the token.
        await RefreshCsrfTokenAsync(client);

        var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");
        Assert.NotNull(me);
        return me;
    }

    public static async Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string email,
        string password = DefaultPassword)
    {
        if (!client.DefaultRequestHeaders.Contains(CsrfHeaderName))
        {
            await RefreshCsrfTokenAsync(client);
        }

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });

        if (response.IsSuccessStatusCode)
        {
            await RefreshCsrfTokenAsync(client);
        }

        return response;
    }

    public static async Task LogoutAsync(HttpClient client)
    {
        if (!client.DefaultRequestHeaders.Contains(CsrfHeaderName))
        {
            await RefreshCsrfTokenAsync(client);
        }

        var response = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        await RefreshCsrfTokenAsync(client);
    }
}
