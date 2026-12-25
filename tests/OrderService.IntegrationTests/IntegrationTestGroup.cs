using Xunit;

namespace OrderService.IntegrationTests;

/// <summary>
/// Shares one running application and one set of containers across all integration tests.
/// </summary>
[CollectionDefinition(Name)]
public class IntegrationTestGroup : ICollectionFixture<CustomWebApplicationFactory>
{
    public const string Name = "Integration";
}
