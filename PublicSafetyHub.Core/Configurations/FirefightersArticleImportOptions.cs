using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Core.Configurations;

public class FirefightersArticleImportOptions : IFirefightersArticleImportOptions
{
    public bool Enabled { get; set; }

    [Required]
    public string ImapHost { get; set; }

    [Range(1, 65535)]
    public int ImapPort { get; set; }

    public string Username { get; set; }

    public string Password { get; set; }
}
