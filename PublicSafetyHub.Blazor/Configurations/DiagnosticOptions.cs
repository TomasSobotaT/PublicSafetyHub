namespace PublicSafetyHub.Blazor.Configurations;

public sealed class DiagnosticOptions : IDiagnosticOptions
{
    public bool Enabled { get; set; }

    public string Url { get; set; }

    public string AppName { get; set; }

    public string Version { get; set; }

    public string Environment { get; set; }

    public bool TracingEnabled { get; set; }
}
