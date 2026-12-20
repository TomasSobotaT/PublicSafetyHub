using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Core.Configurations;

public class ArticleImportOptions : IArticleImportOptions
{
    public TimeOnly MorningTime { get; set; }

    public TimeOnly EveningTime { get; set; }

    [Required]
    public string TimeZoneId { get; set; }
}
