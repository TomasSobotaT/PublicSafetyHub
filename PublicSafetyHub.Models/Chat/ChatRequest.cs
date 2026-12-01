namespace PublicSafetyHub.Models.Chat;

public class ChatRequest
{
    /// <summary>ID existujícího chatu. Bez ID se při úspěšné odpovědi vytvoří nový chat.</summary>
    public Guid? ConversationId { get; set; }

    public string Question { get; set; }
}
