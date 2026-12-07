using System.Net.Mail;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Constants;

namespace PublicSafetyHub.Core.Helpers;

public static class EmailConfigurationHelper
{
    public static void Validate(IEmailOptions emailOptions)
    {
        ArgumentNullException.ThrowIfNull(emailOptions.Smtp);
        ArgumentNullException.ThrowIfNull(emailOptions.Imap);

        var imapOptions = emailOptions.Imap;
        ArgumentOutOfRangeException.ThrowIfLessThan(imapOptions.Port, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(imapOptions.Port, 65535);
        ArgumentOutOfRangeException.ThrowIfLessThan(imapOptions.TimeoutSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(imapOptions.TimeoutSeconds, 300);

        ValidateSmtp(emailOptions.Smtp);
    }

    private static void ValidateSmtp(SmtpOptions smtpOptions)
    {
        if (!smtpOptions.Enabled)
        {
            return;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(smtpOptions.Host);
        ArgumentOutOfRangeException.ThrowIfLessThan(smtpOptions.Port, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(smtpOptions.Port, 65535);
        ArgumentOutOfRangeException.ThrowIfLessThan(smtpOptions.TimeoutSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(smtpOptions.TimeoutSeconds, 300);

        if (string.IsNullOrWhiteSpace(smtpOptions.FromAddress) ||
            smtpOptions.FromAddress.Length > EmailConstants.MaxAddressLength ||
            smtpOptions.FromAddress.IndexOfAny(['\r', '\n', '\0']) >= 0 ||
            !MailAddress.TryCreate(smtpOptions.FromAddress, out var mailbox) ||
            mailbox.Address != smtpOptions.FromAddress)
        {
            throw new InvalidOperationException("EmailOptions:Smtp:FromAddress must be a single valid email address.");
        }

        if (string.IsNullOrWhiteSpace(smtpOptions.Username) != string.IsNullOrWhiteSpace(smtpOptions.Password))
        {
            throw new InvalidOperationException("Configure both EmailOptions:Smtp:Username and EmailOptions:Smtp:Password, or neither for an unauthenticated relay.");
        }
    }
}
