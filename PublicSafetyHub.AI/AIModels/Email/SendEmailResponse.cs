using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.AI.AIModels.Email;

public class SendEmailResponse
{
    public EmailSendStatus Status { get; init; }

    public ApplicationError Error { get; init; }
}
