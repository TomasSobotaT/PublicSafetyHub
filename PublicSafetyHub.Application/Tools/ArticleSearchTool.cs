using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Tools;
using System.ComponentModel;
using PublicSafetyHub.AI.AIModels.ArticleSearch;
using PublicSafetyHub.AI.AIModels.Tools;
using PublicSafetyHub.AI.Tools.Interfaces;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Core.Helpers;
using PublicSafetyHub.Models.Articles;

namespace PublicSafetyHub.Application.Tools;

public class ArticleSearchTool(IArticleService articleService, IStringLocalizer<ToolsMessages> localizer) : IArticleSearchTool
{
    private const int ResultLimit = 5;
    private const int MaxTextLength = 4000;
    private const int MaxSearchTextLength = 2048;

    public async Task<ArticleSearchResponse> SearchArticlesAsync(
        [Description("Search query for stored news articles, at most 2048 characters.")] string searchText,
        CancellationToken cancellationToken,
        [Description("FullText matches words; Semantic matches meaning; Hybrid combines both. Semantic and Hybrid require embeddings.")] SearchMode searchMode = SearchMode.FullText,
        [Description("Optional article source: Police, Firefighters, or Army. Omit to search all types.")] ArticleType? articleType = null)
    {
        if (string.IsNullOrWhiteSpace(searchText) || searchText.Length > MaxSearchTextLength)
        {
            return new ArticleSearchResponse
            {
                Error = ResultHelper.Validation(localizer["Articles_SearchTextInvalid", MaxSearchTextLength]),
            };
        }

        var request = new FilteredRequest<ArticleFilter>
        {
            PageNumber = 1,
            PageSize = ResultLimit,
            Filter = new ArticleFilter
            {
                SearchValue = searchText.Trim(),
                SearchMode = searchMode.ToString(),
                Type = articleType?.ToString(),
            },
        };

        var result = await articleService.GetArticlesAsync(request, cancellationToken);

        if (!result.IsSuccess)
        {
            return new ArticleSearchResponse { Error = result.Error };
        }

        return new ArticleSearchResponse
        {
            Articles =
            [
                .. result.Value.Items.Select(article => new SearchArticle
                {
                    Id = article.Id,
                    Title = article.Title,
                    Url = article.OriginUrl,
                    Text = TextHelper.TruncatePreservingSurrogatePairs(article.Content, MaxTextLength),
                    IsTextTruncated = article.Content?.Length > MaxTextLength,
                    Type = Enum.Parse<ArticleType>(article.Type),
                    PublishedAt = article.PublishedAt,
                }),
            ],
        };
    }

    public IReadOnlyList<AgentToolFunction> GetFunctions()
    {
        return
        [
            new AgentToolFunction
            {
                Name = "SearchArticles",
                Description = "Search stored public safety news articles using full-text, semantic, or hybrid search, optionally filtered by source type. Returns up to five articles with source URLs and bounded text excerpts, not exact database statistics.",
                Handler = (Func<string, CancellationToken, SearchMode, ArticleType?, Task<ArticleSearchResponse>>)SearchArticlesAsync,
            },
        ];
    }
}
