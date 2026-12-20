namespace PublicSafetyHub.Core.Configurations;

public class AiRoleLimitOptions : AiSearchAndChatLimitOptions
{
    public int? WebSearchPerHour { get; set; }

    public int? InternalAgentPerHour { get; set; }

    public int? SendEmailPerHour { get; set; }
}
