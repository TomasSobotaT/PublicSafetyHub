using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Data.Context;

namespace PublicSafetyHub.Data.Repositories;

public class MainArticleRepository(PublicSafetyHubDbContext dbContext) : ExtendedBaseRepository<MainArticleEntity, int>(dbContext), IMainArticleRepository
{
    public async Task<MainArticleEntity> GetLastMainArticleAsync()
    {
        return await GetQueryable()
            .AsNoTracking()
            .Include(mainArticle => mainArticle.Article)
            .OrderByDescending(mainArticle => mainArticle.CreatedAt)
            .FirstOrDefaultAsync();
    }
}
