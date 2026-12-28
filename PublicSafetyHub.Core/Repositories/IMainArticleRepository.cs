using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Core.Repositories;

public interface IMainArticleRepository : IExtendedBaseRepository<MainArticleEntity, int>
{
    Task<MainArticleEntity> GetLastMainArticleAsync();
}
