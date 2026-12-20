using PublicSafetyHub.Core.Enums;

namespace PublicSafetyHub.Application.ApplicationModels;

public sealed class AiLimitCounterKey(string limitOwnerKey, AiFeature feature) : IEquatable<AiLimitCounterKey>
{
    public string LimitOwnerKey { get; } = limitOwnerKey;

    public AiFeature Feature { get; } = feature;

    public bool Equals(AiLimitCounterKey other)
    {
        return other is not null &&
            string.Equals(LimitOwnerKey, other.LimitOwnerKey, StringComparison.Ordinal) &&
            Feature == other.Feature;
    }

    public override bool Equals(object obj)
    {
        return obj is AiLimitCounterKey other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(LimitOwnerKey, Feature);
    }
}
