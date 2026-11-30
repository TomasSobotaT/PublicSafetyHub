using PublicSafetyHub.Base.Results;

namespace PublicSafetyHub.AI.AIModels.ArticleSearch;

public class ArticleSearchResponse
{
    public IReadOnlyList<SearchArticle> Articles { get; init; } = [];

    public ApplicationError Error { get; init; }
}
