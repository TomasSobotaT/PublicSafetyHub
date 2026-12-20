namespace PublicSafetyHub.Core.Configurations;

public class AiLimitOptions : IAiLimitOptions
{
    public bool Enabled { get; set; }

    public AiSearchAndChatLimitOptions Anonymous { get; set; }

    public AiSearchAndChatLimitOptions Authenticated { get; set; }

    public AiSearchAndChatLimitOptions PowerUser { get; set; }

    public AiSearchAndChatLimitOptions Admin { get; set; }

    public AiSearchAndChatLimitOptions AnonymousIp { get; set; }
}
