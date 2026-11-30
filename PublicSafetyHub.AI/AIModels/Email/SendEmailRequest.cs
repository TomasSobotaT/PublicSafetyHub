namespace PublicSafetyHub.AI.AIModels.Email;

public class SendEmailRequest
{
    public string To { get; init; }

    public string Subject { get; init; }

    public string Body { get; init; }
}
