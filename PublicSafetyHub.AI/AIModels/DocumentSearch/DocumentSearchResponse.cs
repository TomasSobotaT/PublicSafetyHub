using PublicSafetyHub.Base.Results;

namespace PublicSafetyHub.AI.AIModels.DocumentSearch;

public class DocumentSearchResponse
{
    public IReadOnlyList<DocumentSearchItem> Documents { get; init; } = [];

    public ApplicationError Error { get; init; }
}
