namespace PublicSafetyHub.Core.Configurations;

public interface IAiLimitOptions
{
    bool? Enabled { get; }
    AiRoleLimitOptions Anonymous { get; }
    AiRoleLimitOptions Authenticated { get; }
    AiRoleLimitOptions PowerUser { get; }
    AiRoleLimitOptions Admin { get; }
    AiSearchAndChatLimitOptions AnonymousIp { get; }
}
