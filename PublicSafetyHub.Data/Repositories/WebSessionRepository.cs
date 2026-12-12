using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Data.Context;

namespace PublicSafetyHub.Data.Repositories;

public class WebSessionRepository(PublicSafetyHubDbContext dbContext) : BaseRepository<WebSessionEntity, Guid>(dbContext), IWebSessionRepository
{
    public Task<WebSessionEntity> GetBySessionIdHashAsync(string sessionIdHash)
    {
        return GetQueryable()
            .AsNoTracking()
            .SingleOrDefaultAsync(webSession => webSession.SessionIdHash == sessionIdHash);
    }

    public override void Delete(WebSessionEntity webSession)
    {
        webSession.ProtectedRefreshToken = string.Empty;
        base.Delete(webSession);
    }
}
