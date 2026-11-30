using PublicSafetyHub.AI.AIModels.Email;

namespace PublicSafetyHub.AI.Tools.Interfaces;

public interface IEmailTool
{
    Task<SendEmailResponse> SendEmailAsync(string to, string subject, string body);
}
