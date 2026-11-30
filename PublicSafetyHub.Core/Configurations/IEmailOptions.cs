namespace PublicSafetyHub.Core.Configurations;

public interface IEmailOptions
{
    SmtpOptions Smtp { get; }

    ImapOptions Imap { get; }
}
