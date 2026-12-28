using Microsoft.Extensions.Localization;
using PublicSafetyHub.Blazor.BuilderExtensions;
using PublicSafetyHub.Localization.Client.Articles;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PublicSafetyHub.Blazor.Helpers;
using PublicSafetyHub.Blazor.Errors;
using PublicSafetyHub.Blazor.Models;
using PublicSafetyHub.Blazor.Services.Interfaces;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Blazor.Services;

public sealed class ArticlesService([FromKeyedServices(DependencyInjectionExtension.AuthenticatedApiClient)] HttpClient httpClient, IStringLocalizer<ArticlesMessages> localizer) : IArticlesService
{
    public async Task<ApiPagedResult<Article>> GetArticlesAsync(
        int pageNumber,
        int pageSize,
        string articleType,
        string searchText,
        string searchMode,
        DateOnly? publishedFrom = null,
        DateOnly? publishedTo = null)
    {
        var url = FormattableString.Invariant($"api/v1/articles?PageNumber={pageNumber}&PageSize={pageSize}");

        if (!string.IsNullOrWhiteSpace(articleType))
        {
            url += $"&Filter.Type={Uri.EscapeDataString(articleType)}";
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            url += $"&Filter.SearchValue={Uri.EscapeDataString(searchText)}&Filter.SearchMode={Uri.EscapeDataString(searchMode)}";
        }

        if (publishedFrom.HasValue)
        {
            url += $"&Filter.PublishedFrom={ArticleListUrlHelper.FormatDate(publishedFrom)}";
        }

        if (publishedTo.HasValue)
        {
            url += $"&Filter.PublishedTo={ArticleListUrlHelper.FormatDate(publishedTo)}";
        }

        using var response = await httpClient.GetAsync(url);

        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.TooManyRequests)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new ApiResponseException(response.StatusCode, ApiErrorHelper.GetMessage(body, localizer["List_LoadFailed"]));
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<ApiPagedResult<Article>>() ?? throw new JsonException(localizer["List_ResponseMissing"]);
    }

    public async Task<MainArticle> GetMainArticleAsync()
    {
        using var response = await httpClient.GetAsync("api/v1/articles/main");

        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.NoContent)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<MainArticle>();
    }
}
