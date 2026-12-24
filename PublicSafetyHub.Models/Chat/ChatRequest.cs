namespace PublicSafetyHub.Models.Chat;

public class ChatRequest
{
    public Guid? ConversationId { get; set; }

    public string Question { get; set; }
}
