using PublicSafetyHub.AI.AIModels.DocumentSearch;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.AI.Tools.Interfaces;

public interface IDocumentSearchTool
{
    Task<DocumentSearchResponse> SearchDocumentsAsync(string searchText, SearchMode searchMode = SearchMode.FullText);
}
