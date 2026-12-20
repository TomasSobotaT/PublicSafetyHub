namespace PublicSafetyHub.Core.Configurations;

public interface IAiLimitOptions
{
    bool Enabled { get; }

    AiSearchAndChatLimitOptions Anonymous { get; }

    AiSearchAndChatLimitOptions Authenticated { get; }

    AiSearchAndChatLimitOptions PowerUser { get; }

    AiSearchAndChatLimitOptions Admin { get; }

    AiSearchAndChatLimitOptions AnonymousIp { get; }
}
