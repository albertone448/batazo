using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Auth;

namespace Batazo.Api.Tests.Infrastructure;

public static class AuthTestHelpers
{
    public const string DefaultPassword = "Valida123!";

    public static async Task<CurrentUserResponse> RegisterAndSignInAsync(
        HttpClient client,
        string email = "usuario@example.com",
        string username = "usuario_1",
        string password = DefaultPassword)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            username,
            password,
            confirmPassword = password,
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");
        Assert.NotNull(me);
        return me;
    }

    public static Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string email,
        string password = DefaultPassword) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });
}
