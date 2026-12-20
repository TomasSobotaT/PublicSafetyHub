namespace PublicSafetyHub.Application.ApplicationModels;

public sealed class AiLimitRule(string limitOwnerKey, int limit)
{
    public string LimitOwnerKey { get; } = limitOwnerKey;

    public int Limit { get; } = limit;
}
