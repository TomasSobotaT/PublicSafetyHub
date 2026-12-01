using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Core.Repositories;

public interface IChatAgentSessionRepository : IExtendedBaseRepository<ChatAgentSessionEntity, Guid>
{
    Task<ChatAgentSessionEntity> GetChatAgentSessionAsync(Guid conversationId, string agentName);
}
