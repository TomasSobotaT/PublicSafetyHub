using AutoMapper;
using Microsoft.Extensions.Localization;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Localization.Server.Api;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Application.Services;

public class MainArticleService(IMainArticleRepository mainArticleRepository, IMapper mapper, IStringLocalizer<ApiMessages> localizer) : IMainArticleService
{
    public async Task<ApplicationResult<MainArticle>> GetLastMainArticleAsync()
    {
        var mainArticle = await mainArticleRepository.GetLastMainArticleAsync();

        if (mainArticle is null)
        {
            return ResultHelper.NotFound(localizer["Articles_MainNotFound"]);
        }

        return mapper.Map<MainArticle>(mainArticle);
    }
}
