namespace PublicSafetyHub.Blazor.Configurations;

public interface IAnalyticsOptions
{
    bool Enabled { get; }

    string MeasurementId { get; }
}
