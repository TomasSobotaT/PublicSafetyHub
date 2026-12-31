using System.Net.Sockets;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Integration.IntegrationModels;
using PublicSafetyHub.Integration.Repositories.Interfaces;

namespace PublicSafetyHub.Integration.Repositories;

public class EmailRepository(
    ISmtpClient smtpClient,
    IImapClient imapClient,
    IEmailOptions emailOptions,
    ILogger<EmailRepository> logger)
    : IEmailRepository
{
    public async Task<EmailSendStatus> SendEmailAsync(string to, string subject, string body, string htmlBody = null)
    {
        var smtpOptions = emailOptions.Smtp;

        if (!smtpOptions.Enabled)
        {
            return EmailSendStatus.NotSent;
        }

        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress(smtpOptions.FromName, smtpOptions.FromAddress));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        var bodyBuilder = new BodyBuilder { TextBody = body, HtmlBody = htmlBody };
        message.Body = bodyBuilder.ToMessageBody();

        smtpClient.Timeout = smtpOptions.TimeoutSeconds * 1000;
        var sendStarted = false;
        var accepted = false;

        try
        {
            var socketOptions = GetSocketOptions(smtpOptions);

            await smtpClient.ConnectAsync(smtpOptions.Host, smtpOptions.Port, socketOptions);

            if (!smtpOptions.DisableTls && !string.IsNullOrWhiteSpace(smtpOptions.Username))
            {
                await smtpClient.AuthenticateAsync(smtpOptions.Username, smtpOptions.Password);
            }

            sendStarted = true;
            await smtpClient.SendAsync(message);

            accepted = true;
            await smtpClient.DisconnectAsync(true);

            return EmailSendStatus.Accepted;
        }
        catch (SmtpCommandException exception)
        {
            logger.LogError(exception, "SMTP command failed. Message accepted: {Accepted}.", accepted);
            return accepted ? EmailSendStatus.Accepted : EmailSendStatus.NotSent;
        }
        catch (Exception exception) when (exception is IOException or SocketException or SmtpProtocolException or
            SslHandshakeException or MailKit.Security.AuthenticationException or
            System.Security.Authentication.AuthenticationException or NotSupportedException or TimeoutException)
        {
            var status = accepted ? EmailSendStatus.Accepted : sendStarted ? EmailSendStatus.Unknown : EmailSendStatus.NotSent;
            logger.LogError(exception, "SMTP operation failed. Send status: {Status}.", status);
            return status;
        }
        finally
        {
            if (smtpClient.IsConnected)
            {
                try
                {
                    await smtpClient.DisconnectAsync(false);
                }
                catch (Exception exception) when (exception is IOException or SocketException or SmtpProtocolException or SmtpCommandException)
                {
                    logger.LogWarning(exception, "Failed to close the SMTP connection.");
                }
            }
        }
    }

    public async Task<IReadOnlyList<EmailMessage>> GetEmailsAsync()
    {
        var imapOptions = emailOptions.Imap;

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Prague");
        var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone).Date;
        var firstDate = today.AddDays(-2);
        var endDate = today.AddDays(1);
        var emails = new List<EmailMessage>();
        imapClient.Timeout = imapOptions.TimeoutSeconds * 1000;

        try
        {
            var socketOptions = imapOptions.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

            await imapClient.ConnectAsync(imapOptions.Host, imapOptions.Port, socketOptions);
            await imapClient.AuthenticateAsync(imapOptions.Username, imapOptions.Password);

            var inbox = imapClient.Inbox;
            await inbox.OpenAsync(FolderAccess.ReadOnly);

            var searchQuery = SearchQuery.DeliveredAfter(firstDate.AddDays(-5))
                .And(SearchQuery.DeliveredBefore(endDate.AddDays(1)));

            var messageIds = await inbox.SearchAsync(searchQuery);

            if (messageIds.Count > 0)
            {
                var summaries = await inbox.FetchAsync(messageIds, MessageSummaryItems.UniqueId | MessageSummaryItems.InternalDate | MessageSummaryItems.Envelope);

                foreach (var summary in summaries)
                {
                    var from = summary.Envelope?.From?.ToString() ?? string.Empty;
                    var subject = summary.Envelope?.Subject ?? string.Empty;

                    if (!from.Contains("mv.gov", StringComparison.OrdinalIgnoreCase) || !subject.Contains("HZSČR", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (!summary.InternalDate.HasValue)
                    {
                        throw new InvalidDataException("Email has no IMAP delivery date.");
                    }

                    var receivedAt = summary.InternalDate.Value;
                    var deliveredOn = TimeZoneInfo.ConvertTime(receivedAt, timeZone).Date;

                    if (deliveredOn >= firstDate && deliveredOn < endDate)
                    {
                        using var message = await inbox.GetMessageAsync(summary.UniqueId);

                        emails.Add(new EmailMessage
                        {
                            MessageId = message.MessageId,
                            From = message.From.ToString(),
                            To = message.To.ToString(),
                            Subject = message.Subject,
                            TextBody = message.TextBody,
                            HtmlBody = message.HtmlBody,
                            ReceivedAt = receivedAt.UtcDateTime,
                        });
                    }
                }
            }

            await imapClient.DisconnectAsync(true);

            return emails;
        }
        finally
        {
            if (imapClient.IsConnected)
            {
                try
                {
                    await imapClient.DisconnectAsync(false);
                }
                catch (Exception exception) when (exception is IOException or SocketException or ImapProtocolException or ImapCommandException)
                {
                    logger.LogWarning(exception, "Failed to close the IMAP connection.");
                }
            }
        }
    }

    private static SecureSocketOptions GetSocketOptions(SmtpOptions smtpOptions)
    {
        return (smtpOptions.UseSsl, smtpOptions.DisableTls) switch
        {
            (true, false) => SecureSocketOptions.SslOnConnect,
            (false, false) => SecureSocketOptions.StartTls,
            (false, true) => SecureSocketOptions.None,
            (true, true) => throw new InvalidOperationException("EmailOptions:Smtp:DisableTls cannot be combined with UseSsl.")
        };
    }
}
