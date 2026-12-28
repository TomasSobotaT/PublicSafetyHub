namespace PublicSafetyHub.Models.Articles;

public class MainArticle
{
    public int Id { get; set; }

    public int ArticleId { get; set; }

    public string Headline { get; set; }

    public string ImageUrl { get; set; }

    public string OriginUrl { get; set; }

    public string Type { get; set; }

    public DateTime PublishedAt { get; set; }
}
