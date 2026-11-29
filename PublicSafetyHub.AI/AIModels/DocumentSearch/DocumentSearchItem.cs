namespace PublicSafetyHub.AI.AIModels.DocumentSearch;

public class DocumentSearchItem
{
    public Guid Id { get; init; }

    public string Title { get; init; }

    public string Url { get; init; }

    public string Text { get; init; }

    public bool IsTextTruncated { get; init; }
}
