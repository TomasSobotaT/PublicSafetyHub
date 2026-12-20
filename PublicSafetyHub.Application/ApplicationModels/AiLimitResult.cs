using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.ApplicationModels;

public sealed class AiLimitResult(AiLimitDecision decision, TimeSpan? retryAfter = null)
{
    public AiLimitDecision Decision { get; } = decision;

    public bool IsAllowed => Decision == AiLimitDecision.Allowed;

    public TimeSpan? RetryAfter { get; } = retryAfter;
}
