using PublicSafetyHub.Blazor.Models;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IArticlesService
{
    Task<ApiPagedResult<Article>> GetArticlesAsync(
        int pageNumber,
        int pageSize,
        string articleType,
        string searchText,
        string searchMode,
        DateOnly? publishedFrom = null,
        DateOnly? publishedTo = null);

    Task<MainArticle> GetMainArticleAsync();
}
