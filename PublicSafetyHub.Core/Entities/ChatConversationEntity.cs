using PublicSafetyHub.Base.Entities.Base;

namespace PublicSafetyHub.Core.Entities;

public class ChatConversationEntity : ExtendedBaseEntity<Guid>
{
    public int? UserId { get; set; }

    public UserEntity User { get; set; }

    public Guid? AnonymousOwnerId { get; set; }

    public string Title { get; set; }
}
