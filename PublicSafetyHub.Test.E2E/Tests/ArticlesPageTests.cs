using PublicSafetyHub.Test.E2E.Infrastructure;
using PublicSafetyHub.Test.E2E.Pages;
using Xunit;

namespace PublicSafetyHub.Test.E2E.Tests;

[Collection(nameof(E2ECollection))]
[Trait("Category", "E2E")]
[Trait("Feature", "Articles")]
public class ArticlesPageTests : E2ETestBase
{
    [Fact]
    public async Task LoadArticles_WhenPageIsOpened_ShouldDisplayArticlesAsync()
    {
        var expectedCount = 20;
        var articlesPage = new ArticlePage(Page);

        await Page.GotoAsync("/");

        await Expect(articlesPage.ArticleCards).ToHaveCountAsync(expectedCount);
    }


    [Fact]
    public async Task FilterArticles_WhenPoliceFilterActive_ShouldDisplayPoliceArticlesAsync()
    {
        var expectedCount = 1;
        var articlesPage = new ArticlePage(Page);

        await Page.GotoAsync("/");
        await articlesPage.PoliceCategoryLink.ClickAsync();

        await Expect(articlesPage.ArticleCards).ToHaveCountAsync(expectedCount);
        await Expect(articlesPage.ArticleCards.First).ToContainTextAsync("Policie");
    }

    [Fact]
    public async Task FilterArticles_WhenFulltextSearch_ShouldDisplayFilteredArticlesAsync()
    {
        var searchTerm = "Policie";
        var expectedCount = 1;
        var articlesPage = new ArticlePage(Page);

        await Page.GotoAsync("/");
        await articlesPage.SearchInput.FillAsync(searchTerm);
        await articlesPage.SearchButton.ClickAsync();

        await Expect(articlesPage.ArticleCards).ToHaveCountAsync(expectedCount);
        await Expect(articlesPage.ArticleCards.First).ToContainTextAsync(searchTerm);
    }

    [Fact]
    public async Task LoadArticles_WhenNextArticlesAvailable_ShouldDisplayArticlesAsync()
    {
        var expectedCount = 26;
        var articlesPage = new ArticlePage(Page);
        var cookieBanner = new CookieBanner(Page);

        await Page.GotoAsync("/");
        await cookieBanner.RejectOptionalButton.ClickAsync();
        await Expect(cookieBanner.Banner).ToBeHiddenAsync();

        await articlesPage.LoadMoreArticlesButton.ClickAsync();

        await Expect(articlesPage.ArticleCards).ToHaveCountAsync(expectedCount);
        await Expect(articlesPage.LoadMoreArticlesButton).ToBeHiddenAsync();
    }
}
