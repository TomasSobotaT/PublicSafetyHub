using PublicSafetyHub.Base.Entities.Base;

namespace PublicSafetyHub.Core.Entities;

public class WebSessionEntity : BaseEntity<Guid>
{
    public string SessionIdHash { get; set; }

    public string ProtectedRefreshToken { get; set; }

    public string AuthorizationId { get; set; }

    public DateTime ExpiresAt { get; set; }
}
