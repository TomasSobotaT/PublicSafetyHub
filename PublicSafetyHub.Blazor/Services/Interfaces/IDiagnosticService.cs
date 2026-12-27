namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IDiagnosticService : IAsyncDisposable
{
    Task SetConsentAsync(bool granted);

    Task PushEventAsync(string name, IReadOnlyDictionary<string, string> attributes = null);

    Task PushErrorAsync(string errorType, string phase, string reason = null);

    Task PushLogAsync(string level, string message, IReadOnlyDictionary<string, string> attributes = null);
}
