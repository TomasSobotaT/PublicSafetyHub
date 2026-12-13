using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Integration.IntegrationModels;

namespace PublicSafetyHub.Integration.Repositories.Interfaces;

public interface IEmailRepository
{
    Task<EmailSendStatus> SendEmailAsync(string to, string subject, string body, string htmlBody = null);

    Task<IReadOnlyList<EmailMessage>> GetEmailsAsync();
}
