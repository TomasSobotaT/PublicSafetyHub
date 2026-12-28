using System.Text.Json;
using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using PublicSafetyHub.AI.Agents.Interfaces;
using PublicSafetyHub.AI.AIModels.MainArticle;
using PublicSafetyHub.AI.Services.Interfaces;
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
    IImageGenerationService imageGenerationService,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    IStringLocalizer<ApiMessages> localizer,
    ILogger<MainArticleService> logger) : IMainArticleService
{
    private const string ImagesUrlPrefix = "/images/main-articles";
    private const string ImagesFolder = "wwwroot" + ImagesUrlPrefix;
    public async Task<ApplicationResult<MainArticle>> GetLastMainArticleAsync()
    {
        var mainArticle = await mainArticleRepository.GetLastMainArticleAsync();

        if (mainArticle is null)
        {
            return ResultHelper.NotFound(localizer["Articles_MainNotFound"]);
        }

        return mapper.Map<MainArticle>(mainArticle);
    }

    public async Task<ApplicationResult<MainArticle>> SelectAndSaveMainArticleAsync(int hoursBack)
    {
        var now = DateTime.UtcNow;
        if (hoursBack <= 0 || hoursBack > (now - DateTime.MinValue).TotalHours)
        {
            return ResultHelper.Validation(localizer["Articles_InvalidHoursBack"]);
        }

        var mainArticleDateFrom = now.AddHours(-hoursBack);
        var mainArticleLimit = 30;

        var articles = await articleRepository.GetArticlesPublishedSinceAsync(mainArticleDateFrom, mainArticleLimit);

        if (articles.Count == 0)
        {
            return ResultHelper.NotFound(localizer["Articles_NoMainCandidates"]);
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
            return ResultHelper.Unavailable(localizer["Articles_MainGenerationFailed"]);
        }

        var selectedArticleEntity = articles.FirstOrDefault(item => item.Id == selectedArticle.ArticleId);

        if (selectedArticleEntity is null)
        {
            logger.LogWarning("Main article agent returned unknown article ID {ArticleId}.", selectedArticle.ArticleId);
            return ResultHelper.Unavailable(localizer["Articles_MainGenerationFailed"]);
        }

        if (string.IsNullOrWhiteSpace(selectedArticle.ImagePrompt))
        {
            logger.LogWarning("Main article agent returned an empty image prompt for article {ArticleId}.", selectedArticleEntity.Id);
            return ResultHelper.Unavailable(localizer["Articles_MainGenerationFailed"]);
        }

        var imageBytes = await imageGenerationService.GenerateImageAsync(selectedArticle.ImagePrompt);

        if (imageBytes is null || imageBytes.Length == 0)
        {
            logger.LogWarning("Image generation returned no image for article {ArticleId}.", selectedArticleEntity.Id);
            return ResultHelper.Unavailable(localizer["Articles_MainGenerationFailed"]);
        }

        var imageUrl = await SaveImageAsync(imageBytes);

        var mainArticle = new MainArticleEntity
        {
            ArticleId = selectedArticleEntity.Id,
            Headline = string.IsNullOrWhiteSpace(selectedArticle.Headline) ? selectedArticleEntity.Title : selectedArticle.Headline,
            ImageUrl = imageUrl
        };

        await mainArticleRepository.AddAsync(mainArticle);
        await unitOfWork.SaveChangesAsync();
        logger.LogInformation("Selected main article {ArticleId} with image {ImageUrl}.", selectedArticleEntity.Id, imageUrl);

        mainArticle.Article = selectedArticleEntity;
        return mapper.Map<MainArticle>(mainArticle);
    }

    private static async Task<string> SaveImageAsync(byte[] imageBytes)
    {
        Directory.CreateDirectory(ImagesFolder);
        var fileName = $"{Guid.NewGuid():N}.webp";
        var filePath = Path.Combine(ImagesFolder, fileName);
        await File.WriteAllBytesAsync(filePath, imageBytes);

        return $"{ImagesUrlPrefix}/{fileName}";
    }
}
