using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Data.Context;

namespace PublicSafetyHub.Data.Repositories;

public class ChatConversationRepository(PublicSafetyHubDbContext dbContext)
    : ExtendedBaseRepository<ChatConversationEntity, Guid>(dbContext), IChatConversationRepository
{
}
