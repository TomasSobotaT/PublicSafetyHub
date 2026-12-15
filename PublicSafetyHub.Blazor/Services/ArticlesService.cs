using System.Net.Http.Json;
using System.Text.Json;
using PublicSafetyHub.Blazor.Helpers;
using PublicSafetyHub.Blazor.Models;
using PublicSafetyHub.Blazor.Services.Interfaces;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Blazor.Services;

public sealed class ArticlesService(HttpClient httpClient) : IArticlesService
{
    private Task<ApiPagedResult<Article>> initialPage;

    internal async Task PreloadFirstPageAsync()
    {
        var load = GetArticlesAsync(1, ArticleListUrlHelper.PageSize, null, string.Empty, ArticleListUrlHelper.FullText);
        initialPage = load;

        try
        {
            await load;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or OperationCanceledException)
        {
        }
    }

    public async Task<ApiPagedResult<Article>> GetArticlesAsync(int pageNumber, int pageSize, string articleType, string searchText, string searchMode)
    {
        var initial = initialPage;
        initialPage = null;

        if (initial is not null && pageNumber == 1 && pageSize == ArticleListUrlHelper.PageSize &&
            string.IsNullOrWhiteSpace(articleType) && string.IsNullOrWhiteSpace(searchText))
        {
            return await initial;
        }

        var url = FormattableString.Invariant($"api/v1/articles?PageNumber={pageNumber}&PageSize={pageSize}");

        if (!string.IsNullOrWhiteSpace(articleType))
        {
            url += $"&Filter.Type={Uri.EscapeDataString(articleType)}";
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            url += $"&Filter.SearchValue={Uri.EscapeDataString(searchText)}&Filter.SearchMode={Uri.EscapeDataString(searchMode)}";
        }

        var page = await httpClient.GetFromJsonAsync<ApiPagedResult<Article>>(url);

        return page ?? throw new JsonException("Odpověď API neobsahuje stránku článků.");
    }
}
