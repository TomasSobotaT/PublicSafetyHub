namespace PublicSafetyHub.Core.Configurations;

public class EmailOptions : IEmailOptions
{
    public SmtpOptions Smtp { get; set; }

    public ImapOptions Imap { get; set; }
}
