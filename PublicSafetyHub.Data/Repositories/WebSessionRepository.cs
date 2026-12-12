using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Data.Context;

namespace PublicSafetyHub.Data.Repositories;

public class WebSessionRepository(PublicSafetyHubDbContext dbContext) : BaseRepository<WebSessionEntity, Guid>(dbContext), IWebSessionRepository
{
    public async Task<WebSessionEntity> GetBySessionIdHashForUpdateAsync(string sessionIdHash)
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Locking a web session requires an active transaction.");
        }

        var webSessionEntities = GetQueryable().Where(webSession => webSession.SessionIdHash == sessionIdHash);

        var affectedRows = await webSessionEntities.ExecuteUpdateAsync(setters => setters.SetProperty(webSession => webSession.ExpiresAt, webSession => webSession.ExpiresAt));

        if (affectedRows == 0)
        {
            return null;
        }

        return await webSessionEntities.SingleOrDefaultAsync();
    }

    public override void Delete(WebSessionEntity webSession)
    {
        webSession.ProtectedRefreshToken = string.Empty;
        base.Delete(webSession);
    }
}
