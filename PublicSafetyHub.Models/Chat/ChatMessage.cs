using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Models.Chat;

public class ChatMessage
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    public long Sequence { get; set; }

    public ChatMessageRole Role { get; set; }

    public string Content { get; set; }

    public IReadOnlyList<ChatSource> Sources { get; set; } = [];

    public DateTime CreatedAt { get; set; }
}
