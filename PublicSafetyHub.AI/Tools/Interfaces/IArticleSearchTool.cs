using PublicSafetyHub.AI.AIModels.ArticleSearch;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.AI.Tools.Interfaces;

public interface IArticleSearchTool
{
    Task<ArticleSearchResponse> SearchArticlesAsync(string searchText, SearchMode searchMode = SearchMode.FullText, ArticleType? articleType = null);
}
