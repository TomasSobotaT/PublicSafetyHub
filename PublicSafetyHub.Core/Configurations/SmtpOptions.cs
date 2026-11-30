namespace PublicSafetyHub.Core.Configurations;

public class SmtpOptions
{
    public bool Enabled { get; set; }

    public string Host { get; set; }

    public int Port { get; set; }

    public bool UseSsl { get; set; }

    public string Username { get; set; }

    public string Password { get; set; }

    public string FromAddress { get; set; }

    public string FromName { get; set; }

    public int TimeoutSeconds { get; set; }
}
