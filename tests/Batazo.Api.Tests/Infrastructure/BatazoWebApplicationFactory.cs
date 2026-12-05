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

    private int _clientIpCounter;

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

    public HttpClient CreateApiClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
        });

        // Give each test client a distinct IP via X-Forwarded-For so real rate-limit
        // policies stay active without cross-test interference.
        var sequence = Interlocked.Increment(ref _clientIpCounter);
        var octet3 = (sequence / 250) % 250;
        var octet4 = (sequence % 250) + 1;
        client.DefaultRequestHeaders.Add("X-Forwarded-For", $"198.51.{octet3}.{octet4}");
        return client;
    }

    public async Task ResetDatabaseAsync()
    {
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
