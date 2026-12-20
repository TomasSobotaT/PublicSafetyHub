using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Client.Articles;
using System.Net.Http.Json;
using System.Text.Json;
using PublicSafetyHub.Blazor.Helpers;
using PublicSafetyHub.Blazor.Models;
using PublicSafetyHub.Blazor.Services.Interfaces;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Blazor.Services;

public sealed class ArticlesService(HttpClient httpClient, IStringLocalizer<ArticlesMessages> localizer) : IArticlesService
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

        var page = await httpClient.GetFromJsonAsync<ApiPagedResult<Article>>(url);

        return page ?? throw new JsonException(localizer["List_ResponseMissing"]);
    }
}
