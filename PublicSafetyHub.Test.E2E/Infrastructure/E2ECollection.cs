using Xunit;

namespace PublicSafetyHub.Test.E2E.Infrastructure;

[CollectionDefinition(nameof(E2ECollection))]
public sealed class E2ECollection : ICollectionFixture<E2EWebApplicationFactory>
{
}
