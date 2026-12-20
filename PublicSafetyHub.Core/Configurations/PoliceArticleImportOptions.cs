using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Core.Configurations;

public class PoliceArticleImportOptions : IPoliceArticleImportOptions
{
    [Required]
    [Url]
    public string BaseUrl { get; set; }

    [Required]
    public string ListPath { get; set; }

    public bool Enabled { get; set; }
}
