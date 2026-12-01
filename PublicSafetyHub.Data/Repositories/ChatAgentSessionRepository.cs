using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Data.Context;

namespace PublicSafetyHub.Data.Repositories;

public class ChatAgentSessionRepository(PublicSafetyHubDbContext dbContext)
    : ExtendedBaseRepository<ChatAgentSessionEntity, Guid>(dbContext), IChatAgentSessionRepository
{
    public Task<ChatAgentSessionEntity> GetChatAgentSessionAsync(Guid conversationId, string agentName)
    {
        return dbContext.ChatAgentSessions.AsNoTracking()
            .SingleOrDefaultAsync(session => session.ConversationId == conversationId && session.AgentName == agentName);
    }
}
