using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Batazo.Api.Contracts.Auth;
using Batazo.Api.Tests.Infrastructure;

namespace Batazo.Api.Tests.Profile;

public sealed class ProfileEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task UpdateUsername_with_available_name_updates_current_user()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "perfil@example.com", "nombre_viejo");

        var response = await client.PutAsJsonAsync("/api/profile/username", new
        {
            username = "nombre_nuevo",
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");
        Assert.NotNull(me);
        Assert.Equal("nombre_nuevo", me.Username);
    }

    [Fact]
    public async Task UpdateUsername_with_taken_name_returns_400_field_error()
    {
        using var firstClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(firstClient, "uno@example.com", "ocupado");

        using var secondClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(secondClient, "dos@example.com", "libre");

        var response = await secondClient.PutAsJsonAsync("/api/profile/username", new
        {
            username = "OCUPADO",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("username", out _));
    }

    [Fact]
    public async Task UpdateUsername_without_session_returns_401()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RefreshCsrfTokenAsync(client);

        var response = await client.PutAsJsonAsync("/api/profile/username", new
        {
            username = "sin_sesion",
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_with_valid_current_password_allows_login_with_new_password()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "clave@example.com", "cambia_clave");

        const string newPassword = "NuevaPassword1!";
        var response = await client.PostAsJsonAsync("/api/profile/password", new
        {
            currentPassword = AuthTestHelpers.DefaultPassword,
            newPassword,
            confirmPassword = newPassword,
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        await AuthTestHelpers.RefreshCsrfTokenAsync(client);
        await AuthTestHelpers.LogoutAsync(client);

        var oldLogin = await AuthTestHelpers.LoginAsync(client, "clave@example.com", AuthTestHelpers.DefaultPassword);
        Assert.Equal(HttpStatusCode.BadRequest, oldLogin.StatusCode);

        var newLogin = await AuthTestHelpers.LoginAsync(client, "clave@example.com", newPassword);
        Assert.Equal(HttpStatusCode.NoContent, newLogin.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_with_wrong_current_password_returns_400_field_error()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "clave2@example.com", "cambia_clave2");

        var response = await client.PostAsJsonAsync("/api/profile/password", new
        {
            currentPassword = "Incorrecta1!",
            newPassword = "NuevaPassword1!",
            confirmPassword = "NuevaPassword1!",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("currentPassword", out _));
    }
}
