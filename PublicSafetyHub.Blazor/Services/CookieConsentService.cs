using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PublicSafetyHub.Blazor.Enums;
using PublicSafetyHub.Blazor.Models.Cookies;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.Services;

public sealed class CookieConsentService(IJSRuntime jsRuntime, IAnalyticsService analyticsService) : ICookieConsentService
{
    private const int CurrentVersion = 1;
    private static readonly TimeSpan ConsentLifetime = TimeSpan.FromDays(180);
    private static readonly TimeSpan AllowedClockSkew = TimeSpan.FromMinutes(5);
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true
    };

    private readonly SemaphoreSlim gate = new(1, 1);
    private IJSObjectReference module;
    private DotNetObjectReference<CookieConsentService> selfReference;
    private IJSObjectReference storageSubscription;
    private IJSObjectReference bannerSubscription;
    private bool initialized;
    private bool disposed;

    public CookieConsentStatus Status { get; private set; } = CookieConsentStatus.Unknown;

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

            var storedDecisionJson = await jsModule.InvokeAsync<string>("readConsent");
            var storedDecision = ParseAndValidateDecision(storedDecisionJson);
            ApplyStoredDecision(storedDecision);
            await SyncAnalyticsAsync(reloadIfRevoked: false);
            Changed?.Invoke();
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException)
        {
            Status = CookieConsentStatus.Unknown;
            Decision = null;
            IsBannerOpen = true;
            StorageUnavailable = true;
            Changed?.Invoke();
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
        StorageUnavailable = false;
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
        return SaveDecisionAsync(analytics: true);
    }

    public Task RejectOptionalAsync()
    {
        return SaveDecisionAsync(analytics: false);
    }

    public Task SavePreferencesAsync(bool analytics)
    {
        return SaveDecisionAsync(analytics);
    }

    [JSInvokable]
    public async Task HandleStorageChangedAsync(string newValue)
    {
        if (disposed)
        {
            return;
        }

        await gate.WaitAsync();

        try
        {
            var wasGranted = Status == CookieConsentStatus.Granted;
            var storedDecision = ParseAndValidateDecision(newValue);
            ApplyStoredDecision(storedDecision);
            await SyncAnalyticsAsync(reloadIfRevoked: wasGranted && Status != CookieConsentStatus.Granted);
            Changed?.Invoke();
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
        return module ??= await jsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/cookies.js");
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

    private void ApplyStoredDecision(CookieConsentDecision decision)
    {
        if (decision is null)
        {
            Status = CookieConsentStatus.Unknown;
            Decision = null;
            IsBannerOpen = true;
            IsSettingsExpanded = false;
            return;
        }

        Decision = decision;
        Status = decision.Analytics ? CookieConsentStatus.Granted : CookieConsentStatus.Declined;
        IsBannerOpen = false;
        IsSettingsExpanded = false;
    }

    private async Task SaveDecisionAsync(bool analytics)
    {
        if (disposed)
        {
            return;
        }

        await gate.WaitAsync();

        try
        {
            var wasGranted = Status == CookieConsentStatus.Granted;
            var decision = new CookieConsentDecision(CurrentVersion, DateTimeOffset.UtcNow, analytics);
            var json = JsonSerializer.Serialize(decision, SerializerOptions);
            var jsModule = await GetModuleAsync();
            var saved = await jsModule.InvokeAsync<bool>("writeConsent", json);

            if (!saved)
            {
                StorageUnavailable = true;

                if (!analytics)
                {
                    await analyticsService.StopAndCleanupAsync(reloadIfStarted: false);
                }

                Changed?.Invoke();
                return;
            }

            StorageUnavailable = false;
            ApplyStoredDecision(decision);
            await SyncAnalyticsAsync(reloadIfRevoked: wasGranted && !analytics);
            Changed?.Invoke();
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException)
        {
            StorageUnavailable = true;

            if (!analytics)
            {
                await analyticsService.StopAndCleanupAsync(reloadIfStarted: false);
            }

            Changed?.Invoke();
        }
        finally
        {
            gate.Release();
        }
    }

    private Task SyncAnalyticsAsync(bool reloadIfRevoked)
    {
        return Status == CookieConsentStatus.Granted
            ? analyticsService.StartAsync()
            : analyticsService.StopAndCleanupAsync(reloadIfRevoked);
    }

    private static CookieConsentDecision ParseAndValidateDecision(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        try
        {
            var decision = JsonSerializer.Deserialize<CookieConsentDecision>(raw, SerializerOptions);

            if (decision is null || decision.Version != CurrentVersion || IsExpired(decision))
            {
                return null;
            }

            return decision with { DecidedAt = decision.DecidedAt.ToUniversalTime() };
        }
        catch (JsonException)
        {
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

        return now - decision.DecidedAt > ConsentLifetime;
    }
}
