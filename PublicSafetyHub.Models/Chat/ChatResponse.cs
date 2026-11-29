namespace PublicSafetyHub.Models.Chat;

public class ChatResponse
{
    public string Answer { get; set; }

    public IReadOnlyList<ChatSource> Sources { get; set; } = [];

    public bool IsQuestionTruncated { get; set; }
}
