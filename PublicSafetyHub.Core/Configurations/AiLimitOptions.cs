namespace PublicSafetyHub.Core.Configurations;

public class AiLimitOptions : IAiLimitOptions
{
    public bool? Enabled { get; set; }

    public AiRoleLimitOptions Anonymous { get; set; }

    public AiRoleLimitOptions Authenticated { get; set; }

    public AiRoleLimitOptions PowerUser { get; set; }

    public AiRoleLimitOptions Admin { get; set; }

    public AiSearchAndChatLimitOptions AnonymousIp { get; set; }
}
