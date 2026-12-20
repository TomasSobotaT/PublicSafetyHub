using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Core.Configurations;

public class ArticleEmbeddingOptions : IArticleEmbeddingOptions
{
    public bool Enabled { get; set; }

    [Range(0.01, 168)]
    public double IntervalHours { get; set; }

    [Range(1, 32)]
    public int BatchSize { get; set; }
}
