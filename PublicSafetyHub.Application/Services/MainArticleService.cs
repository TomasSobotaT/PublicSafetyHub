using System.Text.Json;
using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using PublicSafetyHub.AI.Agents.Interfaces;
using PublicSafetyHub.AI.AIModels.MainArticle;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Core.Constants;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Localization.Server.Api;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Application.Services;

public class MainArticleService(
    IMainArticleRepository mainArticleRepository,
    IArticleRepository articleRepository,
    [FromKeyedServices(AgentNames.MainArticleAgent)] IAgent mainArticleAgent,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    IStringLocalizer<ApiMessages> localizer,
    ILogger<MainArticleService> logger) : IMainArticleService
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

    public async Task SelectAndSaveMainArticleAsync()
    {
        var mainArticleDateFrom = DateTime.UtcNow.AddHours(-24);
        var mainArticleLimit = 30;

        var articles = await articleRepository.GetArticlesPublishedSinceAsync(mainArticleDateFrom, mainArticleLimit);

        if (articles.Count == 0)
        {
            return;
        }

        var prompt = JsonSerializer.Serialize(articles.Select(article => new
        {
            id = article.Id,
            type = article.Type.ToString(),
            title = article.Title,
            content = article.Content
        }),
        JsonSerializerOptions.Web);

        var agent = mainArticleAgent.CreateAgent(tools: [], allowWebSearch: false);

        var response = await agent.RunAsync<MainArticleSelectionResult>(prompt);

        var selectedArticle = response.Result;

        if (selectedArticle is null)
        {
            logger.LogWarning("Main article agent returned an empty result.");
            return;
        }

        var selectedArticleEntity = articles.FirstOrDefault(item => item.Id == selectedArticle.ArticleId);

        if (selectedArticleEntity is null)
        {
            logger.LogWarning("Main article agent returned unknown article ID {ArticleId}.", selectedArticle.ArticleId);
            return;
        }

        await mainArticleRepository.AddAsync(new MainArticleEntity
        {
            ArticleId = selectedArticleEntity.Id,
            Headline = string.IsNullOrWhiteSpace(selectedArticle.Headline) ? selectedArticleEntity.Title : selectedArticle.Headline
        });

        await unitOfWork.SaveChangesAsync();
        logger.LogInformation("Selected main article {ArticleId}.", selectedArticleEntity.Id);
    }
}
