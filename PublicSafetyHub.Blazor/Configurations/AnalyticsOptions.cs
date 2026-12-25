namespace PublicSafetyHub.Blazor.Configurations;

public sealed class AnalyticsOptions : IAnalyticsOptions
{
    public bool Enabled { get; set; }

    public string MeasurementId { get; set; }
}
