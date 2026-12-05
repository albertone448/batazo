using Batazo.Domain.Notifications;
using Batazo.Infrastructure.Identity;
using Batazo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Testcontainers.PostgreSql;

namespace Batazo.Api.Tests.Infrastructure;

public sealed class BatazoWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly DateTimeOffset DefaultUtcNow = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18")
        .WithDatabase("batazo_tests")
        .WithUsername("batazo")
        .WithPassword("batazo_test_password")
        .Build();

    public FakeTimeProvider TimeProvider { get; } = new(DefaultUtcNow);

    public FakeEmailSender EmailSender { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Batazo"] = _postgres.GetConnectionString(),
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(TimeProvider);

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(EmailSender);
        });
    }

    public HttpClient CreateApiClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        HandleCookies = true,
    });

    public async Task ResetDatabaseAsync()
    {
        TimeProvider.SetUtcNow(DefaultUtcNow);
        EmailSender.Clear();

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();

        // Truncate every application and Identity table while keeping migration history
        // and the Data Protection key ring (which is cached in memory by the host).
        const string sql = """
            DO $$
            DECLARE
                tables text;
            BEGIN
                SELECT string_agg(format('%I.%I', schemaname, tablename), ', ')
                INTO tables
                FROM pg_tables
                WHERE schemaname = 'public'
                  AND tablename NOT IN ('__EFMigrationsHistory', 'data_protection_keys');

                IF tables IS NOT NULL THEN
                    EXECUTE 'TRUNCATE TABLE ' || tables || ' RESTART IDENTITY CASCADE';
                END IF;
            END $$;
            """;

        await db.Database.ExecuteSqlRawAsync(sql);
        await Services.SeedAdminAsync();
    }

    public async Task AssignRoleAsync(Guid userId, string role)
    {
        using var scope = Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId.ToString());
        Assert.NotNull(user);

        var result = await userManager.AddToRoleAsync(user, role);
        Assert.True(result.Succeeded);
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        // Force host startup and migrations once for the collection.
        using var _ = CreateApiClient();
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
