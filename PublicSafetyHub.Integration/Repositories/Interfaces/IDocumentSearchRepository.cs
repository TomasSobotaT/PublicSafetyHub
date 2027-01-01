using PublicSafetyHub.Integration.IntegrationModels;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Integration.Repositories.Interfaces;

public interface IDocumentSearchRepository
{
    Task IndexAsync(SearchDocument document, CancellationToken cancellationToken);

    Task<IReadOnlyList<SearchDocument>> SearchAsync(string searchText, int limit, SearchMode searchMode, CancellationToken cancellationToken, float[] queryEmbedding = null);
}
