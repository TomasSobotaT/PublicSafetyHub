namespace PublicSafetyHub.Blazor.Logging;

public sealed class DiagnosticLoggerProvider(IServiceProvider serviceProvider) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new DiagnosticLogger(categoryName, serviceProvider);

    public void Dispose() { }
}
