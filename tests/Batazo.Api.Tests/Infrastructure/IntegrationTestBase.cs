namespace Batazo.Api.Tests.Infrastructure;

[Collection(ApiTestCollection.Name)]
public abstract class IntegrationTestBase(BatazoWebApplicationFactory factory) : IAsyncLifetime
{
    protected BatazoWebApplicationFactory Factory { get; } = factory;

    protected HttpClient CreateClient() => Factory.CreateApiClient();

    public Task InitializeAsync() => Factory.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;
}
