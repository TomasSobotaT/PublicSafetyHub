using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IMainArticleService
{
    Task<ApplicationResult<MainArticle>> GetLastMainArticleAsync();

    Task<ApplicationResult<MainArticle>> SelectAndSaveMainArticleAsync(int hoursBack);
}
