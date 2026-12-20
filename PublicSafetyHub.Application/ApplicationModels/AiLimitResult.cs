using Microsoft.Extensions.Localization;
using PublicSafetyHub.Base.Results;
using PublicSafetyHub.Core.Enums;
using PublicSafetyHub.Localization.Server.Api;

namespace PublicSafetyHub.Application.ApplicationModels;

public sealed class AiLimitResult(AiLimitDecision decision, TimeSpan? waitTime = null)
{
    public AiLimitDecision Decision { get; } = decision;

    public bool IsAllowed => Decision == AiLimitDecision.Allowed;

    public ApplicationError ToApplicationError(IStringLocalizer<ApiMessages> localizer)
    {
        return Decision switch
        {
            AiLimitDecision.LimitExceeded => ResultHelper.TooManyRequests(waitTime.HasValue
                ? localizer["AiLimit_ExceededWithWait", Math.Ceiling(waitTime.Value.TotalMinutes)]
                : localizer["AiLimit_Exceeded"]),
            AiLimitDecision.Forbidden => ResultHelper.Forbidden(localizer["AiLimit_Forbidden"]),
            AiLimitDecision.MissingIdentity => ResultHelper.Unauthorized(localizer["AiLimit_IdentityRequired"]),
            _ => throw new InvalidOperationException("An allowed AI operation has no application error.")
        };
    }
}
