using Microsoft.JSInterop;
using PublicSafetyHub.Blazor.Configurations;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.Services;

public class AnalyticsService(IJSRuntime jsRuntime, IAnalyticsOptions options, ILogger<AnalyticsService> logger) : IAnalyticsService
{
    private IJSObjectReference module;

    private bool isStarted;

    public bool IsConfigured => options.Enabled && !string.IsNullOrWhiteSpace(options.MeasurementId);

    public async Task StartAsync()
    {
        if (!IsConfigured)
        {
            return;
        }

        try
        {
            var jsModule = await GetModuleAsync();
            isStarted = await jsModule.InvokeAsync<bool>("start", options.MeasurementId.Trim());
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException)
        {
            logger.LogError(exception, "Starting analytics failed.");
            isStarted = false;
        }
    }

    public async Task StopAndCleanupAsync(bool reloadIfStarted)
    {
        try
        {
            var jsModule = await GetModuleAsync();
            var tagWasStarted = isStarted || await jsModule.InvokeAsync<bool>("isTagStarted");
            await jsModule.InvokeVoidAsync("stop");
            await jsModule.InvokeVoidAsync("clearAnalyticsCookies");
            isStarted = false;

            if (reloadIfStarted && tagWasStarted)
            {
                await jsModule.InvokeVoidAsync("reload");
            }
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException)
        {
            logger.LogError(exception, "Stopping analytics failed.");
            isStarted = false;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (module is null)
        {
            GC.SuppressFinalize(this);
            return;
        }

        try
        {
            await module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
        finally
        {
            module = null;
            GC.SuppressFinalize(this);
        }
    }

    private async Task<IJSObjectReference> GetModuleAsync()
    {
        if (module is not null)
        {
            return module;
        }

        module = await jsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/analytics.js");
        return module;
    }
}
