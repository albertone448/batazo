namespace Batazo.Api.Tests.Infrastructure;

[CollectionDefinition(Name)]
public sealed class ApiTestCollection : ICollectionFixture<BatazoWebApplicationFactory>
{
    public const string Name = "Api";
}
