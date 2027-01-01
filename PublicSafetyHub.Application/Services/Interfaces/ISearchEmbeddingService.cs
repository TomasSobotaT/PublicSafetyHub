using PublicSafetyHub.Base.Results;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface ISearchEmbeddingService
{
    Task<ApplicationResult<float[]>> GetSearchEmbeddingAsync(string searchText, CancellationToken cancellationToken);
}
