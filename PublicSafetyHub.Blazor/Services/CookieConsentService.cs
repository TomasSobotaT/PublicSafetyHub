using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PublicSafetyHub.Blazor.Enums;
using PublicSafetyHub.Blazor.Models.Cookies;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.Services;

public sealed class CookieConsentService(
    IJSRuntime jsRuntime,
    IAnalyticsService analyticsService,
    IDiagnosticService diagnosticService,
    ILogger<CookieConsentService> logger) : ICookieConsentService
{
    private const int CookieVersion = 1;
    private static readonly TimeSpan ConsentLifetime = TimeSpan.FromDays(180);
    private static readonly TimeSpan AllowedClockSkew = TimeSpan.FromMinutes(5);
    private readonly SemaphoreSlim gate = new(1, 1);
    private IJSObjectReference module;
    private DotNetObjectReference<CookieConsentService> selfReference;
    private IJSObjectReference storageSubscription;
    private IJSObjectReference bannerSubscription;
    private bool initialized;
    private bool disposed;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true
    };

    public CookieConsentStatus AnalyticsStatus => GetStatus(Decision?.Analytics);

    public CookieConsentStatus DiagnosticsStatus => GetStatus(Decision?.Diagnostics);

    public CookieConsentDecision Decision { get; private set; }

    public bool IsBannerOpen { get; private set; }

    public bool IsSettingsExpanded { get; private set; }

    public bool OpenedFromFooter { get; private set; }

    public bool StorageUnavailable { get; private set; }

    public event Action Changed;

    public async Task InitializeAsync()
    {
        if (disposed)
        {
            return;
        }

        await gate.WaitAsync();

        try
        {
            if (initialized)
            {
                return;
            }

            initialized = true;
            var jsModule = await GetModuleAsync();

            selfReference = DotNetObjectReference.Create(this);
            storageSubscription = await jsModule.InvokeAsync<IJSObjectReference>("subscribeStorage", selfReference);

            await RefreshDecisionAsync(initialLoad: true);
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException)
        {
            logger.LogError(exception, "Initializing cookie consent failed.");
            await HandleStorageFailureAsync();
        }
        finally
        {
            gate.Release();
        }
    }

    public Task ObserveBannerOffsetAsync(ElementReference element)
    {
        return SetBannerObserverAsync(element);
    }

    public Task StopObservingBannerOffsetAsync()
    {
        return SetBannerObserverAsync(null);
    }

    public void OpenSettingsFromFooter()
    {
        OpenedFromFooter = true;
        IsSettingsExpanded = true;
        IsBannerOpen = true;
        Changed?.Invoke();
    }

    public void ToggleSettingsExpanded()
    {
        IsSettingsExpanded = !IsSettingsExpanded;
        Changed?.Invoke();
    }

    public void ClearOpenedFromFooter()
    {
        OpenedFromFooter = false;
    }

    public Task AcceptAllAsync()
    {
        return SavePreferencesAsync(analytics: true, diagnostics: true);
    }

    public Task RejectOptionalAsync()
    {
        return SavePreferencesAsync(analytics: false, diagnostics: false);
    }

    [JSInvokable]
    public async Task HandleStorageChangedAsync(bool fromAnotherTab)
    {
        if (disposed || (StorageUnavailable && !fromAnotherTab))
        {
            return;
        }

        await gate.WaitAsync();

        try
        {
            await RefreshDecisionAsync();
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException)
        {
            logger.LogError(exception, "Refreshing cookie consent after storage change failed.");
            await HandleStorageFailureAsync();
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        await gate.WaitAsync();

        try
        {
            await DisposeSubscriptionAsync(bannerSubscription);
            await DisposeSubscriptionAsync(storageSubscription);

            if (module is not null)
            {
                await module.DisposeAsync();
            }
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException)
        {
        }
        finally
        {
            bannerSubscription = null;
            storageSubscription = null;
            module = null;
            selfReference?.Dispose();
            selfReference = null;
            gate.Dispose();
            GC.SuppressFinalize(this);
        }
    }

    private async Task<IJSObjectReference> GetModuleAsync()
    {
        return module ??= await jsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/cookies.js?v=2");
    }

    private async Task SetBannerObserverAsync(ElementReference? element)
    {
        if (disposed)
        {
            return;
        }

        await gate.WaitAsync();

        try
        {
            await DisposeSubscriptionAsync(bannerSubscription);
            bannerSubscription = null;

            if (element.HasValue)
            {
                var jsModule = await GetModuleAsync();
                bannerSubscription = await jsModule.InvokeAsync<IJSObjectReference>("observeBannerOffset", element.Value);
            }
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException)
        {
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task DisposeSubscriptionAsync(IJSObjectReference subscription)
    {
        if (subscription is null)
        {
            return;
        }

        try
        {
            await using (subscription)
            {
                await subscription.InvokeVoidAsync("dispose");
            }
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException)
        {
        }
    }

    private CookieConsentStatus GetStatus(bool? preference)
    {
        if (!preference.HasValue || Decision is null || IsExpired(Decision))
        {
            return CookieConsentStatus.Unknown;
        }

        return preference.Value ? CookieConsentStatus.Granted : CookieConsentStatus.Declined;
    }

    public async Task SavePreferencesAsync(bool analytics, bool diagnostics)
    {
        if (disposed)
        {
            return;
        }

        await gate.WaitAsync();

        try
        {
            var decision = new CookieConsentDecision(CookieVersion, DateTimeOffset.UtcNow, analytics, diagnostics);
            var json = JsonSerializer.Serialize(decision, SerializerOptions);
            var jsModule = await GetModuleAsync();
            var saved = await jsModule.InvokeAsync<bool>("writeConsent", json);

            if (!saved)
            {
                await HandleStorageFailureAsync();
                return;
            }

            await ApplyDecisionAsync(decision);
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException)
        {
            logger.LogError(exception, "Saving cookie consent preferences failed.");
            await HandleStorageFailureAsync();
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task RefreshDecisionAsync(bool initialLoad = false)
    {
        var jsModule = await GetModuleAsync();
        var raw = await jsModule.InvokeAsync<string>("readConsent");
        var decision = ParseAndValidateDecision(raw);

        if (!initialLoad && decision == Decision && !StorageUnavailable)
        {
            return;
        }

        await ApplyDecisionAsync(decision);
    }

    private async Task ApplyDecisionAsync(CookieConsentDecision decision)
    {
        var wasAnalyticsGranted = Decision?.Analytics == true;
        if (storageSubscription is not null)
        {
            var expiresAt = decision?.DecidedAt.Add(ConsentLifetime).ToUnixTimeMilliseconds();
            await storageSubscription.InvokeVoidAsync("setExpiry", expiresAt);
        }

        Decision = decision;
        StorageUnavailable = false;
        IsBannerOpen = decision is null;
        IsSettingsExpanded = false;

        await diagnosticService.SetConsentAsync(DiagnosticsStatus == CookieConsentStatus.Granted);

        if (AnalyticsStatus == CookieConsentStatus.Granted)
        {
            await analyticsService.StartAsync();
        }
        else
        {
            await analyticsService.StopAndCleanupAsync(reloadIfStarted: wasAnalyticsGranted);
        }

        Changed?.Invoke();
    }

    private async Task HandleStorageFailureAsync()
    {
        Decision = null;
        StorageUnavailable = true;
        IsBannerOpen = true;
        await diagnosticService.SetConsentAsync(false);
        await analyticsService.StopAndCleanupAsync(reloadIfStarted: false);
        Changed?.Invoke();
    }

    private CookieConsentDecision ParseAndValidateDecision(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        try
        {
            var decision = JsonSerializer.Deserialize<CookieConsentDecision>(raw, SerializerOptions);

            if (decision is null || decision.Version != CookieVersion || IsExpired(decision))
            {
                return null;
            }

            return decision with { DecidedAt = decision.DecidedAt.ToUniversalTime() };
        }
        catch (JsonException exception)
        {
            logger.LogError(exception, "Parsing stored cookie consent failed.");
            return null;
        }
    }

    private static bool IsExpired(CookieConsentDecision decision)
    {
        var now = DateTimeOffset.UtcNow;

        if (decision.DecidedAt > now + AllowedClockSkew)
        {
            return true;
        }

        return now - decision.DecidedAt >= ConsentLifetime;
    }
}
