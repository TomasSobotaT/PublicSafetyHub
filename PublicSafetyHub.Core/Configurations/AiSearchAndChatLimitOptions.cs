namespace PublicSafetyHub.Core.Configurations;

public class AiSearchAndChatLimitOptions
{
    public int? SemanticSearchPerHour { get; set; }

    public int? ChatPerHour { get; set; }

    public int? ChatPerDay { get; set; }
}
