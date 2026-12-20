using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Localization.Server.Api;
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
    }

    [Fact]
    public void EvaluateAiLimits_WhenRuleHasNoAvailableUnits_ReturnsLimitExceededWithWaitMessage()
    {
        AiLimitRule[] rules = [new("user:42", 0)];

        var result = aiLimitCounterService.EvaluateAiLimits(AiFeature.SemanticSearch, rules, consume: true);

        Assert.Equal(AiLimitDecision.LimitExceeded, result.Decision);
        var error = result.ToApplicationError(TestLocalizer.Create<ApiMessages>());
        Assert.Equal(ErrorType.TooManyRequests, error.Type);
        Assert.Matches(@"\b(?:[1-9]|[1-5][0-9]|60) min\.", error.Message);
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
