namespace PublicSafetyHub.Models.Articles;

public class ArticleFilter
{
    public string Type { get; set; }

    public string SearchValue { get; set; }

    public string SearchMode { get; set; }

    public DateOnly? PublishedFrom { get; set; }

    public DateOnly? PublishedTo { get; set; }
}
