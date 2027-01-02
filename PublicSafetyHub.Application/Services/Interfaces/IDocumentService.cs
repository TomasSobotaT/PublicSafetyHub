using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Models.Documents;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IDocumentService
{
    Task<ApplicationResult<Guid>> SaveDocumentAsync(Document document, CancellationToken cancellationToken);

    Task<ApplicationResult<IReadOnlyList<Document>>> SearchDocumentsAsync(string searchText, CancellationToken cancellationToken, int limit = 5, SearchMode searchMode = SearchMode.FullText);
}
