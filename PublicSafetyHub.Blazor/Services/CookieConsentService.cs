using System.Text.Json;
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
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly SemaphoreSlim gate = new(1, 1);
    private IJSObjectReference module;
    private DotNetObjectReference<CookieConsentService> selfReference;
    private IJSObjectReference storageSubscription;
    private bool initialized;

    public CookieConsentStatus Status { get; private set; } = CookieConsentStatus.Unknown;

    public CookieConsentDecision Decision { get; private set; }

    public bool IsBannerOpen { get; private set; }

    public bool IsSettingsExpanded { get; private set; }

    public bool OpenedFromFooter { get; private set; }

    public bool StorageUnavailable { get; private set; }

    public event Action Changed;

    public async Task<IJSObjectReference> GetModuleAsync()
    {
        if (module is not null)
        {
            return module;
        }

        return await jsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/cookies.js");
    }

    public async Task InitializeAsync()
    {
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
        try
        {
            if (storageSubscription is not null)
            {
                await storageSubscription.InvokeVoidAsync("dispose");
                await storageSubscription.DisposeAsync();
            }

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
            storageSubscription = null;
            module = null;
            selfReference?.Dispose();
            selfReference = null;
            gate.Dispose();
            GC.SuppressFinalize(this);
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
            Decision = decision;
            Status = analytics ? CookieConsentStatus.Granted : CookieConsentStatus.Declined;
            IsBannerOpen = false;
            IsSettingsExpanded = false;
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
            using var document = JsonDocument.Parse(raw);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (!TryReadCurrentVersion(root, out var version) || !TryReadDecidedAt(root, out var decidedAt) || !TryReadAnalyticsConsent(root, out var analytics))
            {
                return null;
            }

            var decision = new CookieConsentDecision(version, decidedAt.ToUniversalTime(), analytics);

            return IsExpired(decision) ? null : decision;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryReadCurrentVersion(JsonElement root, out int version)
    {
        version = 0;
        return root.TryGetProperty("version", out var versionProperty) &&
               versionProperty.ValueKind == JsonValueKind.Number &&
               versionProperty.TryGetInt32(out version) &&
               version == CurrentVersion;
    }

    private static bool TryReadDecidedAt(JsonElement root, out DateTimeOffset decidedAt)
    {
        decidedAt = default;
        return root.TryGetProperty("decidedAt", out var decidedAtProperty) &&
               decidedAtProperty.ValueKind == JsonValueKind.String &&
               DateTimeOffset.TryParse(decidedAtProperty.GetString(), out decidedAt);
    }

    private static bool TryReadAnalyticsConsent(JsonElement root, out bool analytics)
    {
        analytics = false;

        if (!root.TryGetProperty("analytics", out var analyticsProperty) || analyticsProperty.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return false;
        }

        analytics = analyticsProperty.GetBoolean();
        return true;
    }

    private static bool IsExpired(CookieConsentDecision decision)
    {
        if (decision is null)
        {
            return true;
        }

        var now = DateTimeOffset.UtcNow;

        if (decision.DecidedAt > now + AllowedClockSkew)
        {
            return true;
        }

        return now - decision.DecidedAt > ConsentLifetime;
    }
}
