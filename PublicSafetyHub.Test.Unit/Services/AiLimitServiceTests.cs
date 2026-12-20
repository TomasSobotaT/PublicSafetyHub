using System.Net;
using Moq;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Enums;
using Xunit;

namespace PublicSafetyHub.Test.Unit.Services;

[Trait("Category", "Unit")]
[Trait("Feature", "AiLimits")]
public class AiLimitServiceTests
{
    private readonly Mock<IUserContext> userContextMock;
    private readonly Mock<IAiLimitCounterService> aiLimitCounterServiceMock;
    private readonly AiLimitOptions aiLimitOptions;
    private readonly AiLimitService aiLimitService;

    public AiLimitServiceTests()
    {
        userContextMock = new Mock<IUserContext>();
        aiLimitCounterServiceMock = new Mock<IAiLimitCounterService>();
        aiLimitOptions = new AiLimitOptions
        {
            Enabled = true,
            Anonymous = new AiSearchAndChatLimitOptions { ChatPerHour = 10 },
            AnonymousIp = new AiSearchAndChatLimitOptions { ChatPerHour = 50 },
            Authenticated = new AiSearchAndChatLimitOptions { ChatPerHour = 30 }
        };
        aiLimitService = new AiLimitService(userContextMock.Object, aiLimitOptions, aiLimitCounterServiceMock.Object);
    }

    [Fact]
    public void TryConsumeAiLimit_WhenAnonymousIdentityIsValid_EvaluatesCookieAndIpLimitsTogether()
    {
        var anonymousId = Guid.NewGuid();
        var ipAddress = IPAddress.Parse("192.0.2.10");

        userContextMock.Setup(x => x.IsAuthenticated()).Returns(false);
        userContextMock.Setup(x => x.GetAnonymousUserId()).Returns(anonymousId);
        userContextMock.Setup(x => x.GetClientIpAddress()).Returns(ipAddress);
        aiLimitCounterServiceMock
            .Setup(x => x.EvaluateAiLimits(AiFeature.Chat, It.IsAny<IReadOnlyList<AiLimitRule>>(), true))
            .Returns(new AiLimitResult(AiLimitDecision.Allowed));

        var result = aiLimitService.TryConsumeAiLimit(AiFeature.Chat);

        aiLimitCounterServiceMock.Verify(x => x.EvaluateAiLimits(
            AiFeature.Chat,
            It.Is<IReadOnlyList<AiLimitRule>>(rules => rules.Count == 2 &&
                rules.Any(rule => rule.LimitOwnerKey == $"anonymous:{anonymousId:N}" && rule.Limit == 10) &&
                rules.Any(rule => rule.LimitOwnerKey == $"ip:{ipAddress}" && rule.Limit == 50)),
            true), Times.Once);

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public void TryConsumeAiLimit_WhenAuthenticatedUserIdIsMissing_ReturnsMissingIdentity()
    {
        userContextMock.Setup(x => x.IsAuthenticated()).Returns(true);
        userContextMock.Setup(x => x.GetUserId()).Returns((int?)null);

        var result = aiLimitService.TryConsumeAiLimit(AiFeature.Chat);

        aiLimitCounterServiceMock.Verify(x => x.EvaluateAiLimits(
            It.IsAny<AiFeature>(), It.IsAny<IReadOnlyList<AiLimitRule>>(), It.IsAny<bool>()), Times.Never);

        Assert.Equal(AiLimitDecision.MissingIdentity, result.Decision);
    }

    [Fact]
    public void GetAiLimitStatus_WhenFeatureIsForbiddenAndCountingIsDisabled_ReturnsForbidden()
    {
        aiLimitOptions.Enabled = false;
        aiLimitOptions.Anonymous.ChatPerHour = 0;
        userContextMock.Setup(x => x.IsAuthenticated()).Returns(false);

        var result = aiLimitService.GetAiLimitStatus(AiFeature.Chat);

        aiLimitCounterServiceMock.Verify(x => x.EvaluateAiLimits(
            It.IsAny<AiFeature>(), It.IsAny<IReadOnlyList<AiLimitRule>>(), It.IsAny<bool>()), Times.Never);

        Assert.Equal(AiLimitDecision.Forbidden, result.Decision);
    }
}
