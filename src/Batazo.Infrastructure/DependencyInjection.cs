using Batazo.Domain.Notifications;
using Batazo.Domain.Users;
using Batazo.Infrastructure.Email;
using Batazo.Infrastructure.Identity;
using Batazo.Infrastructure.Persistence;
using Batazo.Infrastructure.Scoring;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Batazo.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ConnectionStringsOptions>()
            .Bind(configuration.GetSection(ConnectionStringsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<AdminSeedOptions>()
            .Bind(configuration.GetSection(AdminSeedOptions.SectionName));

        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddTransient<IEmailSender, SmtpEmailSender>();
        services.AddScoped<MatchScoringService>();

        services.AddDbContext<BatazoDbContext>((serviceProvider, options) =>
        {
            var connectionStrings = serviceProvider.GetRequiredService<IOptions<ConnectionStringsOptions>>().Value;

            options.UseNpgsql(connectionStrings.Batazo)
                .UseSnakeCaseNamingConvention();
        });

        // Keys live in the database so sessions, antiforgery tokens and reset links
        // survive restarts and deploys. A fixed name keeps them valid if the app path changes.
        services.AddDataProtection()
            .SetApplicationName("Batazo")
            .PersistKeysToDbContext<BatazoDbContext>();

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // UsernameValidator applies UsernameRules; Identity's own character check would report the same rule twice.
                options.User.AllowedUserNameCharacters = string.Empty;

                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequireDigit = false;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<BatazoDbContext>()
            .AddUserValidator<UsernameValidator>()
            .AddErrorDescriber<SpanishIdentityErrorDescriber>();

        services.AddHealthChecks()
            .AddDbContextCheck<BatazoDbContext>("database");

        return services;
    }
}
