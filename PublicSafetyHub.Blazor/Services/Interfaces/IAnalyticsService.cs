namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IAnalyticsService : IAsyncDisposable
{
    bool IsConfigured { get; }

    Task StartAsync();

    Task StopAndCleanupAsync(bool reloadIfStarted);
}
