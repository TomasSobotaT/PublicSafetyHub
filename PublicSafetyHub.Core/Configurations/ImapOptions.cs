namespace PublicSafetyHub.Core.Configurations;

public class ImapOptions
{
    public string Host { get; set; }

    public int Port { get; set; }

    public bool UseSsl { get; set; }

    public string Username { get; set; }

    public string Password { get; set; }

    public int TimeoutSeconds { get; set; }
}
