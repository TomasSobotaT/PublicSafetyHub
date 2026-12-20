using PublicSafetyHub.Application.ApplicationModels;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.Services;

public sealed class AiLimitCounterService : IAiLimitCounterService
{
    private readonly Lock counterLock = new();
    private readonly Dictionary<AiLimitCounterKey, int> counters = [];
    private DateTimeOffset windowEndsAtUtc;

    public AiLimitResult EvaluateAiLimits(AiFeature feature, IReadOnlyList<AiLimitRule> rules, bool consume)
    {
        lock (counterLock)
        {
            var dateTimeNow = DateTimeOffset.UtcNow;

            if (dateTimeNow >= windowEndsAtUtc)
            {
                counters.Clear();
                var hourStart = new DateTimeOffset(dateTimeNow.Year, dateTimeNow.Month, dateTimeNow.Day, dateTimeNow.Hour, 0, 0, TimeSpan.Zero);
                windowEndsAtUtc = hourStart.AddHours(1);
            }

            var increments = new List<(AiLimitCounterKey Key, int UsedValue)>(rules.Count);

            foreach (var rule in rules)
            {
                var key = new AiLimitCounterKey(rule.LimitOwnerKey, feature);

                counters.TryGetValue(key, out var usedValue);

                if (usedValue >= rule.Limit)
                {
                    return new AiLimitResult(AiLimitDecision.LimitExceeded, windowEndsAtUtc - dateTimeNow);
                }

                if (consume)
                {
                    increments.Add((key, usedValue));
                }
            }

            foreach (var (key, usedValue) in increments)
            {
                counters[key] = usedValue + 1;
            }

            return new AiLimitResult(AiLimitDecision.Allowed);
        }
    }

}
