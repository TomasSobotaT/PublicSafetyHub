using PublicSafetyHub.Base.Entities.Base;

namespace PublicSafetyHub.Core.Entities;

public class MainArticleEntity : ExtendedBaseEntity<int>
{
    public int ArticleId { get; set; }

    public ArticleEntity Article { get; set; }

    public string Headline { get; set; }

    public string ImageUrl { get; set; }
}
