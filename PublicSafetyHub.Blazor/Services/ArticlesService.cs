using System.Net.Http.Json;
using System.Text.Json;
using PublicSafetyHub.Blazor.Services.Interfaces;
using PublicSafetyHub.Models.Articles;
using PublicSafetyHub.Models.Blazor;

namespace PublicSafetyHub.Blazor.Services;

public sealed class ArticlesService(HttpClient httpClient) : IArticlesService
{
    public async Task<ApiPagedResult<Article>> GetArticlesAsync(int pageNumber, int pageSize, string articleType)
    {
        var url = FormattableString.Invariant($"api/v1/articles?PageNumber={pageNumber}&PageSize={pageSize}");

        if (!string.IsNullOrWhiteSpace(articleType))
        {
            url += $"&Filter.Type={Uri.EscapeDataString(articleType)}";
        }

        var page = await httpClient.GetFromJsonAsync<ApiPagedResult<Article>>(url);

        return page ?? throw new JsonException("Odpověď API neobsahuje stránku článků.");
    }
}
