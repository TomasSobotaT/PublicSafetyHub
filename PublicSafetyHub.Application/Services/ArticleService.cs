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

namespace PublicSafetyHub.Application.Services;

public class ArticleService(
    IArticleRepository articleRepository,
    IMapper mapper,
    IValidator<PaginationRequest> paginationRequestValidator,
    IValidator<ArticleFilter> articleFilterValidator,
    IEmbeddingService embeddingService,
    IOpenAiOptions openAiOptions) : IArticleService
{
    public async Task<ApplicationResult<Article>> GetArticleByIdAsync(int id)
    {
        var article = await articleRepository.GetAsync(id);

        if (article is null)
        {
            return ResultHelper.NotFound("Article was not found.");
        }

        var result = mapper.Map<Article>(article);
        RemoveInvalidUrls(result);
        return result;
    }

    public async Task<ApplicationResult<PagedResult<Article>>> GetArticlesAsync(FilteredRequest<ArticleFilter> filteredRequest)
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
                return ResultHelper.Unavailable("Semantic search is not configured.");
            }

            var searchValue = specification.SearchValue.Trim();

            if (embeddingService.GetTokenCount(searchValue) > EmbeddingConstants.MaxInputTokens)
            {
                return ResultHelper.Validation($"SearchValue must not exceed {EmbeddingConstants.MaxInputTokens} tokens for semantic search.");
            }

            var vector = await embeddingService.GenerateAsync(searchValue);

            if (vector.All(value => value == 0))
            {
                return ResultHelper.Unavailable("Semantic search could not generate a usable query embedding.");
            }

            specification.QueryEmbedding = new Vector(vector);
        }

        var page = specification.HasSearch
            ? await articleRepository.SearchArticlesAsync(specification, filteredRequest, ArticleProjection.Article, article => article.Id)
            : await articleRepository.GetPagedAsync(specification, filteredRequest, projection: ArticleProjection.Article);

        foreach (var article in page.Items)
        {
            RemoveInvalidUrls(article);
        }

        return page;
    }

    private static void RemoveInvalidUrls(Article article)
    {
        article.OriginUrl = IsHttpUrl(article.OriginUrl) ? article.OriginUrl : null;
        article.ImageUrl = IsHttpUrl(article.ImageUrl) ? article.ImageUrl : null;
    }

    private static bool IsHttpUrl(string value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
