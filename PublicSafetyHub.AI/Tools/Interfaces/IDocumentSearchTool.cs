using PublicSafetyHub.AI.AIModels.DocumentSearch;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.AI.Tools.Interfaces;

public interface IDocumentSearchTool : IAgentTool
{
    Task<DocumentSearchResponse> SearchDocumentsAsync(string searchText, CancellationToken cancellationToken, SearchMode searchMode = SearchMode.FullText);
}
