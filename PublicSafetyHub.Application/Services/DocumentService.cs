using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Api;
using AutoMapper;
using FluentValidation;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Integration.IntegrationModels;
using PublicSafetyHub.Integration.Repositories.Interfaces;
using PublicSafetyHub.Models.Documents;
using PublicSafetyHub.Core.Constants;
using PublicSafetyHub.AI.Services.Interfaces;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.Services;

public class DocumentService(
    IDocumentSearchRepository documentRepository,
    IValidator<Document> documentValidator,
    IMapper mapper,
    IEmbeddingService embeddingService,
    ISearchEmbeddingService searchEmbeddingService,
    IOpenAiOptions openAiOptions,
    IStringLocalizer<ApiMessages> localizer)
    : IDocumentService
{
    public async Task<ApplicationResult<Guid>> SaveDocumentAsync(Document document, CancellationToken cancellationToken)
    {
        if (document is null)
        {
            return ResultHelper.Validation(localizer["Documents_Required"]);
        }

        var validation = await documentValidator.ValidateAsync(document);

        if (!validation.IsValid)
        {
            return ResultHelper.Validation(validation.Errors[0].ErrorMessage);
        }

        if (!IsEmbeddingConfigured())
        {
            return ResultHelper.Unavailable(localizer["Documents_EmbeddingUnavailable"]);
        }

        var embeddingInput = $"Title: {document.Title.Trim()}\n\n{document.Body.Trim()}";

        if (embeddingService.GetTokenCount(embeddingInput) > EmbeddingConstants.MaxInputTokens)
        {
            return ResultHelper.Validation(localizer["Documents_EmbeddingTooLong", EmbeddingConstants.MaxInputTokens]);
        }

        var embedding = await embeddingService.GenerateAsync(embeddingInput, cancellationToken);

        var searchDocument = mapper.Map<SearchDocument>(document);
        searchDocument.Embedding = embedding;

        if (searchDocument.Id == Guid.Empty)
        {
            searchDocument.Id = Guid.NewGuid();
        }

        await documentRepository.IndexAsync(searchDocument, cancellationToken);

        return searchDocument.Id;
    }

    public async Task<ApplicationResult<IReadOnlyList<Document>>> SearchDocumentsAsync(string searchText, CancellationToken cancellationToken, int limit = 5, SearchMode searchMode = SearchMode.FullText)
    {
        if (string.IsNullOrWhiteSpace(searchText) || searchText.Length > 2048)
        {
            return ResultHelper.Validation(localizer["Documents_SearchTextInvalid"]);
        }

        if (limit < 1 || limit > 100)
        {
            return ResultHelper.Validation(localizer["Documents_SearchLimitInvalid"]);
        }

        var normalizedSearchText = searchText.Trim();
        float[] queryEmbedding = null;

        if (searchMode != SearchMode.FullText)
        {
            if (!IsEmbeddingConfigured())
            {
                return ResultHelper.Unavailable(localizer["Documents_SearchUnavailable"]);
            }

            if (embeddingService.GetTokenCount(normalizedSearchText) > EmbeddingConstants.MaxInputTokens)
            {
                return ResultHelper.Validation(localizer["Documents_SearchTooLong", EmbeddingConstants.MaxInputTokens]);
            }

            var embedding = await searchEmbeddingService.GetSearchEmbeddingAsync(normalizedSearchText, cancellationToken);

            if (!embedding.IsSuccess)
            {
                return embedding.Error;
            }

            queryEmbedding = embedding.Value;

            if (queryEmbedding.All(value => value == 0))
            {
                return ResultHelper.Unavailable(localizer["Documents_QueryEmbeddingFailed"]);
            }
        }

        var documents = await documentRepository.SearchAsync(normalizedSearchText, limit, searchMode, cancellationToken, queryEmbedding);

        return mapper.Map<List<Document>>(documents);
    }

    private bool IsEmbeddingConfigured()
    {
        return !string.IsNullOrWhiteSpace(openAiOptions.ApiKey) && !string.IsNullOrWhiteSpace(openAiOptions.EmbeddingModel);
    }
}
