using Microsoft.Playwright;

namespace PublicSafetyHub.Test.E2E.Pages;

public sealed class ArticlePage(IPage page)
{
    public ILocator ArticleList => page.GetByTestId("article-list");

    public ILocator ArticleCards => ArticleList.GetByTestId("article-card");

    public ILocator PoliceCategoryLink => page.GetByTestId("category-link-police");

    public ILocator SearchBar => page.GetByTestId("article-search-bar");

    public ILocator SearchInput => SearchBar.GetByTestId("search-input");

    public ILocator SearchButton => SearchBar.GetByTestId("search-button");

    public ILocator LoadMoreArticlesButton => page.GetByTestId("load-more-articles-button");
}
