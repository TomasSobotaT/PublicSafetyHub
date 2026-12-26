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

        return await dbContext.WebSessions
            .FromSql($"""SELECT * FROM "WebSessions" WHERE "SessionIdHash" = {sessionIdHash} AND NOT "IsDeleted" FOR UPDATE""")
            .AsTracking()
            .SingleOrDefaultAsync();
    }

    public override void Delete(WebSessionEntity webSession)
    {
        webSession.ProtectedRefreshToken = string.Empty;
        base.Delete(webSession);
    }
}
