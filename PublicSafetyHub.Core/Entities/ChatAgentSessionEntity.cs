using PublicSafetyHub.Base.Entities.Base;

namespace PublicSafetyHub.Core.Entities;

public class ChatAgentSessionEntity : ExtendedBaseEntity<Guid>
{
    public Guid ConversationId { get; set; }

    public ChatConversationEntity Conversation { get; set; }

    public string AgentName { get; set; }

    public string StateJson { get; set; }
}
