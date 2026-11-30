using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.AI.AIModels.ArticleSearch;

public class SearchArticle
{
    public int Id { get; init; }

    public string Title { get; init; }

    public string Url { get; init; }

    public string Text { get; init; }

    public bool IsTextTruncated { get; init; }

    public ArticleType Type { get; init; }

    public DateTime? PublishedAt { get; init; }
}
