using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Auth;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Batazo.Api.Tests.Admin;

public sealed class AdminAuthorizationTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Admin_endpoint_without_session_returns_401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/admin/status");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Admin_endpoint_as_regular_user_returns_403()
    {
        using var client = CreateClient();
        var me = await AuthTestHelpers.RegisterAndSignInAsync(
            client,
            email: "normal@example.com",
            username: "normal_user");

        Assert.False(me.IsAdmin);

        var response = await client.GetAsync("/api/admin/status");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Admin_endpoint_as_admin_returns_200_and_me_reports_isAdmin_true()
    {
        using var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(
            client,
            email: "admin@example.com",
            username: "admin_user");

        await Factory.AssignRoleAsync(user.Id, Roles.Admin);

        // Sign out and back in so the cookie receives the Admin role claim.
        await AuthTestHelpers.LogoutAsync(client);
        var login = await AuthTestHelpers.LoginAsync(client, "admin@example.com");
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);

        var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me");
        Assert.NotNull(me);
        Assert.True(me.IsAdmin);

        var response = await client.GetAsync("/api/admin/status");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SeedAdmin_assigns_role_to_existing_user_without_changing_password()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(
            client,
            email: "existente@example.com",
            username: "ya_existe",
            password: AuthTestHelpers.DefaultPassword);

        using var scope = Factory.Services.CreateScope();
        var services = new ServiceCollection();
        services.AddSingleton(scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>());
        services.AddSingleton(scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>());
        services.AddSingleton(scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>());
        services.AddSingleton<IOptions<AdminSeedOptions>>(
            Options.Create(new AdminSeedOptions { Email = "existente@example.com" }));

        using var seedProvider = services.BuildServiceProvider();
        await seedProvider.SeedAdminAsync();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync("existente@example.com");
        Assert.NotNull(user);
        Assert.True(await userManager.IsInRoleAsync(user, Roles.Admin));
        Assert.True(await userManager.CheckPasswordAsync(user, AuthTestHelpers.DefaultPassword));
    }
}
