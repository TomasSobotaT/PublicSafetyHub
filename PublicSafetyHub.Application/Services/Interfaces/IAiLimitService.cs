using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.Services.Interfaces;

public interface IAiLimitService
{
    AiLimitResult GetAiLimitStatus(AiFeature feature);

    AiLimitResult TryConsumeAiLimit(AiFeature feature);
}
