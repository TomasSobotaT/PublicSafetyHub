using PublicSafetyHub.Test.Integration.Infrastructure;
using Xunit;

namespace PublicSafetyHub.Test.Integration.Tests;

[Trait("Category", "Integration")]
[Trait("Feature", "Logs")]
public class LogTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private ApiWebApplicationFactory Factory { get; } = factory;
}
