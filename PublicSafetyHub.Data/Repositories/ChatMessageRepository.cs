using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Data.Context;

namespace PublicSafetyHub.Data.Repositories;

public class ChatMessageRepository(PublicSafetyHubDbContext dbContext)
    : ExtendedBaseRepository<ChatMessageEntity, Guid>(dbContext), IChatMessageRepository
{
}
