using PublicSafetyHub.AI.AIModels.ArticleStatistics;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.AI.Tools.Interfaces;

public interface IArticleStatisticsTool : IAgentTool
{
    Task<ArticleCountResponse> CountArticlesAsync(ArticleType? articleType = null, string searchText = null);
}
