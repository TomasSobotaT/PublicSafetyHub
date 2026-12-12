using PublicSafetyHub.Models.Articles;
using PublicSafetyHub.Models.Blazor;

namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IArticlesService
{
    Task<ApiPagedResult<Article>> GetArticlesAsync(int pageNumber, int pageSize, string articleType, string searchText, string searchMode);
}
