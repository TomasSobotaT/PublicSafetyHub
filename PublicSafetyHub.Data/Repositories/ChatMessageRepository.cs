using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Data.Context;

namespace PublicSafetyHub.Data.Repositories;

public class ChatMessageRepository(PublicSafetyHubDbContext dbContext)
    : ExtendedBaseRepository<ChatMessageEntity, Guid>(dbContext), IChatMessageRepository
{
    public async Task<long> GetLastChatMessageSequenceAsync(Guid conversationId)
    {
        return await dbContext.ChatMessages
            .IgnoreQueryFilters()
            .Where(message => message.ConversationId == conversationId)
            .MaxAsync(message => (long?)message.Sequence) ?? 0;
    }
}
