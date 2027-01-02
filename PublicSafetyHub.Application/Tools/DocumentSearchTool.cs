using System.ComponentModel;
using PublicSafetyHub.AI.AIModels.DocumentSearch;
using PublicSafetyHub.AI.AIModels.Tools;
using PublicSafetyHub.AI.Tools.Interfaces;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Core.Helpers;

namespace PublicSafetyHub.Application.Tools;

public class DocumentSearchTool(IDocumentService documentService) : IDocumentSearchTool
{
    private const int ResultLimit = 5;
    private const int MaxTextLength = 4000;

    public async Task<DocumentSearchResponse> SearchDocumentsAsync(
        [Description("Search query for indexed documentation, at most 2048 characters.")] string searchText,
        CancellationToken cancellationToken,
        [Description("FullText matches words; Semantic matches meaning; Hybrid combines both. Semantic and Hybrid require embeddings.")] SearchMode searchMode = SearchMode.FullText)
    {
        var result = await documentService.SearchDocumentsAsync(searchText, cancellationToken, ResultLimit, searchMode);

        if (!result.IsSuccess)
        {
            return new DocumentSearchResponse { Error = result.Error };
        }

        return new DocumentSearchResponse
        {
            Documents =
            [
                .. result.Value.Select(document => new DocumentSearchItem
                {
                    Id = document.Id,
                    Title = document.Title,
                    Url = document.Url,
                    Text = TextHelper.TruncatePreservingSurrogatePairs(document.Body, MaxTextLength),
                    IsTextTruncated = document.Body?.Length > MaxTextLength,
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
                Name = "SearchDocuments",
                Description = "Search indexed documentation using full-text, semantic, or hybrid search. Returns up to five documents with source URLs and bounded text excerpts. Does not search articles or the internet.",
                Handler = (Func<string, CancellationToken, SearchMode, Task<DocumentSearchResponse>>)SearchDocumentsAsync,
            },
        ];
    }
}
