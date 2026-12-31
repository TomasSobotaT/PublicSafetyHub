using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Models.Articles;
using PublicSafetyHub.Test.Integration.Infrastructure;
using System.Net;
using Xunit;

namespace PublicSafetyHub.Test.Integration.Tests;

[Trait("Category", "Integration")]
[Trait("Feature", "Articles")]
public class ArticleTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    [Fact]
    public async Task GetArticles_WithInvalidPageNumber_ReturnsBadRequestAsync()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/articles?PageNumber=0");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task GetArticleById_WithExistingArticle_ReturnsArticleAsync(int articleId)
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync($"/api/v1/articles/{articleId}");
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetArticleById_WithDeletedArticle_ReturnsNotFoundAsync()
    {
        var articleId = 3;
        using var client = factory.CreateClient();
        var response = await client.GetAsync($"/api/v1/articles/{articleId}");
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetArticles_WithTypeFilterAndPagination_ReturnsMatchingArticlesAsync()
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/api/v1/articles?Filter.Type=Army&PageNumber=1&PageSize=20");
        var body = await response.Content.ReadAsStringAsync();
        var articles = System.Text.Json.JsonSerializer.Deserialize<PagedResult<Article>>(body, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(articles);
        Assert.NotEmpty(articles.Items);
        Assert.All(articles.Items, article => Assert.Equal("Army", article.Type.ToString()));
    }

    [Fact]
    public async Task GetArticles_WithFullTextSearch_ReturnsMatchingArticlesAsync()
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/api/v1/articles?Filter.SearchMode=FullText&Filter.SearchValue=Policie&PageNumber=1&PageSize=20");
        var body = await response.Content.ReadAsStringAsync();

        var articles = System.Text.Json.JsonSerializer.Deserialize<PagedResult<Article>>(body, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(articles);
        Assert.NotEmpty(articles.Items);
        Assert.Equal(articles.TotalCount, articles.Items.Count);
    }
}
