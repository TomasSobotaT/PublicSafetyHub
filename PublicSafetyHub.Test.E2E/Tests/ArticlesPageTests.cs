using Microsoft.Playwright;
using PublicSafetyHub.Test.E2E.Infrastructure;
using PublicSafetyHub.Test.E2E.Pages;
using Xunit;

namespace PublicSafetyHub.Test.E2E.Tests;

[Collection(nameof(E2ECollection))]
[Trait("Category", "E2E")]
[Trait("Feature", "Articles")]
public class ArticlesPageTests : E2ETestBase
{
    public async Task LoadArticles_WhenPageIsOpened_ShouldDisplayArticlesAsync()
    {
        var articlesPage = new ArticlePage(Page);
        await Page.GotoAsync("/");

    }
}
