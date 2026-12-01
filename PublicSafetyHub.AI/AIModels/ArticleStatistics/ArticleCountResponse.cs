using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.AI.AIModels.ArticleStatistics;

public class ArticleCountResponse
{
    public long? Count { get; init; }

    public ArticleType? ArticleType { get; init; }

    public string SearchText { get; init; }

    public ApplicationError Error { get; init; }
}
