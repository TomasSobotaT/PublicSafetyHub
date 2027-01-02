using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using PublicSafetyHub.AI.Services.Interfaces;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Localization.Server.Api;

namespace PublicSafetyHub.Application.Services;

public sealed class SearchEmbeddingService(
    IEmbeddingService embeddingService,
    IOpenAiOptions openAiOptions,
    IAiLimitService aiLimitService,
    [FromKeyedServices(typeof(SearchEmbeddingService))] IMemoryCache cache,
    IStringLocalizer<ApiMessages> localizer)
    : ISearchEmbeddingService
{
    public async Task<ApplicationResult<float[]>> GetSearchEmbeddingAsync(string searchText, CancellationToken cancellationToken)
    {
        var cacheKey = GetSearchEmbeddingCacheKey(searchText);

        if (cache.TryGetValue<float[]>(cacheKey, out var cachedVector))
        {
            return cachedVector;
        }

        var limit = aiLimitService.TryConsumeAiLimit(AiFeature.SemanticSearch);

        if (!limit.IsAllowed)
        {
            return limit.ToApplicationError(localizer);
        }

        var vector = await embeddingService.GenerateAsync(searchText, cancellationToken);

        if (vector.Any(value => value != 0))
        {
            cache.Set(cacheKey, vector, new MemoryCacheEntryOptions
            {
                Size = 1,
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
            });
        }

        return vector;
    }

    private (string Prefix, string Model, string TextHash) GetSearchEmbeddingCacheKey(string searchText)
    {
        var textHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(searchText)));
        return ("search-embedding", openAiOptions.EmbeddingModel, textHash);
    }
}
