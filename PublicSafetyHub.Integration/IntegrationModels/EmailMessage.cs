namespace PublicSafetyHub.Integration.IntegrationModels;

public class EmailMessage
{
    public string MessageId { get; init; }

    public string From { get; init; }

    public string To { get; init; }

    public string Subject { get; init; }

    public string TextBody { get; init; }

    public string HtmlBody { get; init; }

    public DateTime ReceivedAt { get; init; }
}
