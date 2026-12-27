namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface IDiagnosticService : IAsyncDisposable
{
    Task SetConsentAsync(bool granted);
}
