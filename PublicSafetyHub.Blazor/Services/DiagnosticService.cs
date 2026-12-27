using Microsoft.JSInterop;
using PublicSafetyHub.Blazor.Configurations;
using PublicSafetyHub.Blazor.Helpers;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.Services;

public sealed class DiagnosticService(IJSRuntime jsRuntime, IDiagnosticOptions options) : IDiagnosticService
{
    private IJSObjectReference module;

    public async Task SetConsentAsync(bool granted)
    {
        try
        {
            if (!granted || !options.Enabled || !UrlHelper.IsHttpsUrl(options.Url))
            {
                if (module is not null)
                {
                    await module.InvokeVoidAsync("stop");
                }

                return;
            }

            module ??= await jsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/grafana.js");

            await module.InvokeVoidAsync("start", new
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

    public async ValueTask DisposeAsync()
    {
        if (module is not null)
        {
            await SetConsentAsync(false);
            await module.DisposeAsync();
        }

        GC.SuppressFinalize(this);
    }
}
