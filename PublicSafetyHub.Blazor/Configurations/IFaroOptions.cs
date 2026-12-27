namespace PublicSafetyHub.Blazor.Configurations;

public interface IFaroOptions
{
    bool Enabled { get; }

    string Url { get; }

    string AppName { get; }

    string Version { get; }

    string Environment { get; }

    bool TracingEnabled { get; }
}
