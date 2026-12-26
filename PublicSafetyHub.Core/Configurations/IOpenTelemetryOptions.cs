namespace PublicSafetyHub.Core.Configurations;

public interface IOpenTelemetryOptions
{
    bool Enabled { get; }

    string ServiceName { get; }

    string Endpoint { get; }

    string Protocol { get; }

    string Headers { get; }
}
