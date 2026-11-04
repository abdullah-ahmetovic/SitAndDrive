namespace Market.Tests.CarTests.IntegrationTests;

public sealed class CarApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("IntegrationTests");
    }
}

// The test classes share one API, because starting two at the same time fails.
[CollectionDefinition(Name)]
public sealed class CarApiCollection : ICollectionFixture<CarApiFactory>
{
    public const string Name = "Car API";
}
