using System.Net;
using PublicSafetyHub.Test.Integration.Infrastructure;
using Xunit;

namespace PublicSafetyHub.Test.Integration.Tests;

[Trait("Category", "Integration")]
[Trait("Feature", "Articles")]
public class ArticlesSmokeTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    [Fact]
    public async Task GetArticles_WithInvalidPageNumber_ReturnsBadRequestAsync()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/articles?PageNumber=0");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
