namespace PublicSafetyHub.Blazor.Services.Interfaces;

/// <summary>
/// Služba pro spuštění a zastavení Google Analytics 4 po souhlasu uživatele.
/// </summary>
public interface IAnalyticsService : IAsyncDisposable
{
    bool IsConfigured { get; }

    Task StartAsync();

    Task StopAndCleanupAsync(bool reloadIfStarted);
}
