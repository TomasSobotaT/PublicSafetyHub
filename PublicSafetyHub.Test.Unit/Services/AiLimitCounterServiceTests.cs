using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Core.Enums;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "AiLimits")]
public class AiLimitCounterServiceTests
{
    private readonly AiLimitCounterService aiLimitCounterService = new();

    [Fact]
    public void EvaluateAiLimits_WhenCheckingStatus_DoesNotConsumeAvailableUnit()
    {
        AiLimitRule[] rules = [new("user:42", 1)];

        var status = aiLimitCounterService.EvaluateAiLimits(AiFeature.Chat, rules, consume: false);
        var result = aiLimitCounterService.EvaluateAiLimits(AiFeature.Chat, rules, consume: true);

        Assert.True(status.IsAllowed);
        Assert.True(result.IsAllowed);
        Assert.Null(result.RetryAfter);
    }

    [Fact]
    public void EvaluateAiLimits_WhenRuleHasNoAvailableUnits_ReturnsLimitExceededWithRetryAfter()
    {
        AiLimitRule[] rules = [new("user:42", 0)];

        var result = aiLimitCounterService.EvaluateAiLimits(AiFeature.SemanticSearch, rules, consume: true);

        Assert.Equal(AiLimitDecision.LimitExceeded, result.Decision);
        Assert.NotNull(result.RetryAfter);
        Assert.InRange(result.RetryAfter.Value, TimeSpan.FromTicks(1), TimeSpan.FromHours(1));
    }

    [Fact]
    public void EvaluateAiLimits_WhenIpRuleRejectsRequest_DoesNotConsumeCookieLimit()
    {
        var cookieRule = new AiLimitRule("anonymous:visitor", 1);
        var ipRule = new AiLimitRule("ip:192.0.2.10", 0);

        var rejected = aiLimitCounterService.EvaluateAiLimits(AiFeature.Chat, [cookieRule, ipRule], consume: true);
        var afterRejection = aiLimitCounterService.EvaluateAiLimits(AiFeature.Chat, [cookieRule], consume: true);

        Assert.Equal(AiLimitDecision.LimitExceeded, rejected.Decision);
        Assert.True(afterRejection.IsAllowed);
    }
}
