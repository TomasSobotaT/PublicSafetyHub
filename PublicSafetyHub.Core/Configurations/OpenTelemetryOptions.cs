namespace PublicSafetyHub.Core.Configurations;

public class OpenTelemetryOptions : IOpenTelemetryOptions
{
    public bool Enabled { get; set; }

    public string ServiceName { get; set; }

    public string Endpoint { get; set; }

    public string Protocol { get; set; }

    public string Headers { get; set; }
}
