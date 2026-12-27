using Microsoft.JSInterop;
using PublicSafetyHub.Blazor.Configurations;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.Services;

public sealed class DiagnosticService(IJSRuntime jsRuntime, IDiagnosticOptions options) : IDiagnosticService
{
    private IJSObjectReference module;
    private bool consentGranted;

    public async Task SetConsentAsync(bool granted)
    {
        consentGranted = granted;

        try
        {
            if (!granted)
            {
                if (module is not null)
                {
                    await module.InvokeVoidAsync("stop");
                }

                return;
            }

            var jsModule = await GetModuleAsync();

            await jsModule.InvokeVoidAsync("start", new
            {
                url = options.Url,
                app = new { name = options.AppName, version = options.Version, environment = options.Environment },
                tracingEnabled = options.TracingEnabled
            });
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException or OperationCanceledException)
        {
        }
    }

    public async Task PushEventAsync(string name, IReadOnlyDictionary<string, string> attributes = null)
    {
        if (!consentGranted || string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        try
        {
            module = await GetModuleAsync();
            await module.InvokeVoidAsync("pushEvent", name, attributes);
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException or OperationCanceledException)
        {
        }
    }

    public async Task PushErrorAsync(string errorType, string phase, string reason = null)
    {
        if (!consentGranted || string.IsNullOrWhiteSpace(errorType))
        {
            return;
        }

        try
        {
            module = await GetModuleAsync();
            await module.InvokeVoidAsync("pushError", errorType, phase, reason);
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException or OperationCanceledException)
        {
        }
    }

    public async Task PushLogAsync(string level, string message, IReadOnlyDictionary<string, string> attributes = null)
    {
        if (!consentGranted || string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        try
        {
            module = await GetModuleAsync();
            await module.InvokeVoidAsync("pushLog", level, message, attributes);
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException or OperationCanceledException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (module is not null)
        {
            await SetConsentAsync(false);
            await module.DisposeAsync();
            module = null;
        }

        GC.SuppressFinalize(this);
    }

    private async Task<IJSObjectReference> GetModuleAsync()
    {
        return module ??= await jsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/grafana.js");
    }
}
