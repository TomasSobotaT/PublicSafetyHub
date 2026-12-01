using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Core.Repositories;

public interface IChatMessageRepository : IExtendedBaseRepository<ChatMessageEntity, Guid>
{
    Task<long> GetLastChatMessageSequenceAsync(Guid conversationId);
}
