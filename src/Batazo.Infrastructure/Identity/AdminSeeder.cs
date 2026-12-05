using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Batazo.Infrastructure.Identity;

public static class AdminSeeder
{
    public static async Task SeedAdminAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<AdminSeedOptions>>().Value;
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(AdminSeeder));

        if (!await roleManager.RoleExistsAsync(Roles.Admin))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(Roles.Admin));
            if (!roleResult.Succeeded)
            {
                var codes = string.Join(", ", roleResult.Errors.Select(e => e.Code));
                throw new InvalidOperationException($"Failed to create role '{Roles.Admin}': {codes}");
            }
        }

        if (string.IsNullOrWhiteSpace(options.Email))
        {
            return;
        }

        var user = await userManager.FindByEmailAsync(options.Email);
        if (user is null)
        {
            if (string.IsNullOrWhiteSpace(options.Username) || string.IsNullOrWhiteSpace(options.Password))
            {
                throw new InvalidOperationException(
                    "SeedAdmin:Username and SeedAdmin:Password are required when the configured admin email does not exist yet.");
            }

            user = new ApplicationUser
            {
                Email = options.Email,
                UserName = options.Username,
            };

            var createResult = await userManager.CreateAsync(user, options.Password);
            if (!createResult.Succeeded)
            {
                var codes = string.Join(", ", createResult.Errors.Select(e => e.Code));
                throw new InvalidOperationException($"Failed to create seeded admin user: {codes}");
            }

            logger.LogInformation("Created initial global admin user {UserId}.", user.Id);
        }

        if (!await userManager.IsInRoleAsync(user, Roles.Admin))
        {
            var addRoleResult = await userManager.AddToRoleAsync(user, Roles.Admin);
            if (!addRoleResult.Succeeded)
            {
                var codes = string.Join(", ", addRoleResult.Errors.Select(e => e.Code));
                throw new InvalidOperationException($"Failed to assign role '{Roles.Admin}': {codes}");
            }

            logger.LogInformation("Assigned role {Role} to user {UserId}.", Roles.Admin, user.Id);
        }
    }
}
