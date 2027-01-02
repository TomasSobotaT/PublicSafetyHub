using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Api;
using AutoMapper;
using FluentValidation;
using Pgvector;
using PublicSafetyHub.Core.Constants;
using PublicSafetyHub.AI.Services.Interfaces;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Specifications;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Application.Projections;
using PublicSafetyHub.Models.Articles;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Core.Helpers;

namespace PublicSafetyHub.Application.Services;

public class ArticleService(
    IArticleRepository articleRepository,
    IMapper mapper,
    IValidator<PaginationRequest> paginationRequestValidator,
    IValidator<ArticleFilter> articleFilterValidator,
    IEmbeddingService embeddingService,
    ISearchEmbeddingService searchEmbeddingService,
    IOpenAiOptions openAiOptions,
    IStringLocalizer<ApiMessages> localizer)
    : IArticleService
{
    public async Task<ApplicationResult<Article>> GetArticleByIdAsync(int id)
    {
        var article = await articleRepository.GetAsync(id);

        if (article is null)
        {
            return ResultHelper.NotFound(localizer["Articles_NotFound"]);
        }

        var result = mapper.Map<Article>(article);
        RemoveInvalidUrls(result);

        return result;
    }

    public async Task<ApplicationResult<PagedResult<Article>>> GetArticlesAsync(FilteredRequest<ArticleFilter> filteredRequest, CancellationToken cancellationToken)
    {
        var validationResult = await paginationRequestValidator.ValidateAsync(filteredRequest);

        if (!validationResult.IsValid)
        {
            return ResultHelper.Validation(validationResult.Errors[0].ErrorMessage);
        }

        if (filteredRequest.Filter is not null)
        {
            var filterValidation = await articleFilterValidator.ValidateAsync(filteredRequest.Filter);

            if (!filterValidation.IsValid)
            {
                return ResultHelper.Validation(filterValidation.Errors[0].ErrorMessage);
            }
        }

        var specification = filteredRequest.Filter is null ? new ArticleSpecification() : mapper.Map<ArticleSpecification>(filteredRequest.Filter);

        if (specification.HasSearch && specification.SearchMode is SearchMode.Semantic or SearchMode.Hybrid)
        {
            if (string.IsNullOrWhiteSpace(openAiOptions.ApiKey) || string.IsNullOrWhiteSpace(openAiOptions.EmbeddingModel))
            {
                return ResultHelper.Unavailable(localizer["Articles_SearchUnavailable"]);
            }

            var searchValue = specification.SearchValue.Trim();

            if (embeddingService.GetTokenCount(searchValue) > EmbeddingConstants.MaxInputTokens)
            {
                return ResultHelper.Validation(localizer["Articles_SearchTooLong", EmbeddingConstants.MaxInputTokens]);
            }

            var embedding = await searchEmbeddingService.GetSearchEmbeddingAsync(searchValue, cancellationToken);

            if (!embedding.IsSuccess)
            {
                return embedding.Error;
            }

            var vector = embedding.Value;

            if (vector.All(value => value == 0))
            {
                return ResultHelper.Unavailable(localizer["Articles_QueryEmbeddingFailed"]);
            }

            specification.QueryEmbedding = new Vector(vector);
        }

        var page = specification.HasSearch
            ? await articleRepository.SearchArticlesAsync(specification, filteredRequest, ArticleProjection.Article, article => article.Id, cancellationToken)
            : await articleRepository.GetPagedAsync(specification, filteredRequest, projection: ArticleProjection.Article);

        foreach (var article in page.Items)
        {
            RemoveInvalidUrls(article);
        }

        return page;
    }

    private static void RemoveInvalidUrls(Article article)
    {
        article.OriginUrl = UrlHelper.IsHttpUrl(article.OriginUrl) ? article.OriginUrl : null;
        article.ImageUrl = UrlHelper.IsHttpUrl(article.ImageUrl) ? article.ImageUrl : null;
    }
}
