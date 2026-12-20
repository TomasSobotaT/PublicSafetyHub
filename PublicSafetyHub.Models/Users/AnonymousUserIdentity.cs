namespace PublicSafetyHub.Models.Users;

public sealed class AnonymousUserIdentity(Guid userId)
{
    public Guid UserId { get; } = userId;
}
