using Microsoft.Extensions.Hosting;

namespace Market.Shared.Constants;

public static class EnvironmentExtensions
{
    public const string IntegrationTests = "IntegrationTests";
    public const string Testing = "Testing";

    public static bool IsTest(this IHostEnvironment env)
        => env.IsEnvironment(IntegrationTests) || env.IsEnvironment(Testing);
}
