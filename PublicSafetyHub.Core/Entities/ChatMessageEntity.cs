using PublicSafetyHub.Base.Entities.Base;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Core.Entities;

public class ChatMessageEntity : ExtendedBaseEntity<Guid>
{
    public Guid ConversationId { get; set; }

    public ChatConversationEntity Conversation { get; set; }

    public long Sequence { get; set; }

    public ChatMessageRole Role { get; set; }

    public string Content { get; set; }

    public string SourcesJson { get; set; }
}
