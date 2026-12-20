using System.ComponentModel.DataAnnotations;

namespace PublicSafetyHub.Core.Configurations;

public class ImapOptions
{
    public string Host { get; set; }

    [Range(1, 65535)]
    public int Port { get; set; }

    public bool UseSsl { get; set; }

    public string Username { get; set; }

    public string Password { get; set; }

    [Range(1, 300)]
    public int TimeoutSeconds { get; set; }
}
