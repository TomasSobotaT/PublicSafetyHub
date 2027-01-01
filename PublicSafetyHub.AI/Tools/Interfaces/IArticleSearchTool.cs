using PublicSafetyHub.AI.AIModels.ArticleSearch;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.AI.Tools.Interfaces;

public interface IArticleSearchTool : IAgentTool
{
    Task<ArticleSearchResponse> SearchArticlesAsync(string searchText, CancellationToken cancellationToken, SearchMode searchMode = SearchMode.FullText, ArticleType? articleType = null);
}
