using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Tools;
using System.ComponentModel;
using PublicSafetyHub.AI.AIModels.ArticleStatistics;
using PublicSafetyHub.AI.AIModels.Tools;
using PublicSafetyHub.AI.Tools.Interfaces;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Application.Tools;

public class ArticleStatisticsTool(IArticleService articleService, IStringLocalizer<ToolsMessages> localizer) : IArticleStatisticsTool
{
    private const int MaxSearchTextLength = 2048;

    public async Task<ArticleCountResponse> CountArticlesAsync(
        CancellationToken cancellationToken,
        [Description("Optional article source: Police, Firefighters (HZS), or Army. Infer the source from the user's intent; Firefighters is suitable for general firefighter-article counts. Omit to count all sources.")] ArticleType? articleType = null,
        [Description("Optional full-text query over article titles and content, at most 2048 characters. Use when the user asks how many articles contain specified words. Uses PostgreSQL simple full-text configuration, without Czech stemming or semantic matching. Omit to count without a text filter.")] string searchText = null)
    {
        if (searchText?.Length > MaxSearchTextLength)
        {
            return new ArticleCountResponse
            {
                Error = ResultHelper.Validation(localizer["Articles_SearchTextTooLong", MaxSearchTextLength]),
            };
        }

        var normalizedSearchText = string.IsNullOrWhiteSpace(searchText) ? null : searchText.Trim();

        var request = new FilteredRequest<ArticleFilter>
        {
            PageNumber = 1,
            PageSize = 1,
            Filter = new ArticleFilter
            {
                Type = articleType?.ToString(),
                SearchValue = normalizedSearchText,
                SearchMode = SearchMode.FullText.ToString(),
            },
        };

        var result = await articleService.GetArticlesAsync(request, cancellationToken);

        if (!result.IsSuccess)
        {
            return new ArticleCountResponse { Error = result.Error };
        }

        return new ArticleCountResponse
        {
            Count = result.Value.TotalCount,
            ArticleType = articleType,
            SearchText = normalizedSearchText,
        };
    }

    public IReadOnlyList<AgentToolFunction> GetFunctions()
    {
        return
        [
            new AgentToolFunction
            {
                Name = "CountArticles",
                Description = "Return the exact count of non-deleted database articles, optionally filtered by source and a full-text query in title or content. Filters combine with AND; each article counts once. Read-only; never estimates from search results. Counts articles, not word occurrences. Requires the PowerUser or Admin role.",
                Handler = (Func<CancellationToken, ArticleType?, string, Task<ArticleCountResponse>>)CountArticlesAsync,
            },
        ];
    }
}
