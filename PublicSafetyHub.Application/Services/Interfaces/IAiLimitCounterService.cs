using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IAiLimitCounterService
{
    AiLimitResult EvaluateAiLimits(AiFeature feature, IReadOnlyList<AiLimitRule> rules, bool consume);
}
