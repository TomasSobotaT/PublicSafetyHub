using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Core.Repositories;

public interface IWebSessionRepository : IBaseRepository<WebSessionEntity, Guid>
{
    Task<WebSessionEntity> GetBySessionIdHashForUpdateAsync(string sessionIdHash);
}
