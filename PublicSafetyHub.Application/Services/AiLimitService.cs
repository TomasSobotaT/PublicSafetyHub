using System.Globalization;
using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.Services;

public sealed class AiLimitService(IUserContext userContext, IAiLimitOptions options, IAiLimitCounterService aiLimitCounterService) : IAiLimitService
{
    public AiLimitResult GetAiLimitStatus(AiFeature feature)
    {
        return EvaluateAiLimit(feature, consume: false);
    }

    public AiLimitResult TryConsumeAiLimit(AiFeature feature)
    {
        return EvaluateAiLimit(feature, consume: true);
    }

    private AiLimitResult EvaluateAiLimit(AiFeature feature, bool consume)
    {
        var tier = GetAiAccessTier();
        var roleOptions = (tier switch
        {
            AiAccessTier.Admin => options.Admin,
            AiAccessTier.PowerUser => options.PowerUser,
            AiAccessTier.Authenticated => options.Authenticated,
            _ => options.Anonymous
        }) ?? throw new InvalidOperationException($"AiLimitOptions configuration for {tier} is missing.");

        var hourlyLimit = GetAiHourlyLimit(roleOptions, feature);

        if (hourlyLimit == 0)
        {
            return new AiLimitResult(AiLimitDecision.Forbidden);
        }

        if (!options.Enabled)
        {
            return new AiLimitResult(AiLimitDecision.Allowed);
        }

        var rules = new List<AiLimitRule>();

        if (tier == AiAccessTier.Anonymous)
        {
            var anonymousId = userContext.GetAnonymousUserId();
            var ipAddress = userContext.GetClientIpAddress();

            if (!anonymousId.HasValue || anonymousId.Value == Guid.Empty || ipAddress is null)
            {
                return new AiLimitResult(AiLimitDecision.MissingIdentity);
            }

            var ipOptions = options.AnonymousIp ?? throw new InvalidOperationException("AiLimitOptions:AnonymousIp is missing.");
            var ipHourlyLimit = GetAiHourlyLimit(ipOptions, feature);

            if (ipHourlyLimit == 0)
            {
                return new AiLimitResult(AiLimitDecision.Forbidden);
            }

            AddAiLimitRule(rules, $"anonymous:{anonymousId.Value:N}", hourlyLimit);
            AddAiLimitRule(rules, $"ip:{ipAddress}", ipHourlyLimit);
        }
        else
        {
            var userId = userContext.GetUserId();

            if (!userId.HasValue)
            {
                return new AiLimitResult(AiLimitDecision.MissingIdentity);
            }

            AddAiLimitRule(rules, $"user:{userId.Value.ToString(CultureInfo.InvariantCulture)}", hourlyLimit);
        }

        return rules.Count == 0
            ? new AiLimitResult(AiLimitDecision.Allowed)
            : aiLimitCounterService.EvaluateAiLimits(feature, rules, consume);
    }

    private AiAccessTier GetAiAccessTier()
    {
        if (!userContext.IsAuthenticated())
        {
            return AiAccessTier.Anonymous;
        }

        if (userContext.IsInAnyRole(UserRole.Admin))
        {
            return AiAccessTier.Admin;
        }

        if (userContext.IsInAnyRole(UserRole.PowerUser))
        {
            return AiAccessTier.PowerUser;
        }

        return AiAccessTier.Authenticated;
    }

    private static int GetAiHourlyLimit(AiSearchAndChatLimitOptions featureLimits, AiFeature feature)
    {
        return RequireAiLimit(feature switch
        {
            AiFeature.SemanticSearch => featureLimits.SemanticSearchPerHour,
            AiFeature.Chat => featureLimits.ChatPerHour,
            _ => throw new ArgumentOutOfRangeException(nameof(feature), feature, null)
        });
    }

    private static int RequireAiLimit(int? limit)
    {
        return limit is >= -1
            ? limit.Value
            : throw new InvalidOperationException("An AiLimitOptions value is missing or lower than -1.");
    }

    private static void AddAiLimitRule(List<AiLimitRule> rules, string limitOwnerKey, int hourlyLimit)
    {
        if (hourlyLimit > 0)
        {
            rules.Add(new AiLimitRule(limitOwnerKey, hourlyLimit));
        }
    }
}
