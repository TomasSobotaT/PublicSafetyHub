using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Core.Configurations;

public class ArmyArticleImportOptions : IArmyArticleImportOptions
{
    [Required]
    [Url]
    public string FeedUrl { get; set; }

    [Required]
    [Url]
    public string BaseUrl { get; set; }

    public bool Enabled { get; set; }
}
