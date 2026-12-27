using Microsoft.AspNetCore.Components;
using PublicSafetyHub.Blazor.Enums;
using PublicSafetyHub.Blazor.Models.Cookies;

namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface ICookieConsentService : IAsyncDisposable
{
    CookieConsentStatus AnalyticsStatus { get; }

    CookieConsentStatus DiagnosticsStatus { get; }

    CookieConsentDecision Decision { get; }

    bool IsBannerOpen { get; }

    bool IsSettingsExpanded { get; }

    bool OpenedFromFooter { get; }

    bool StorageUnavailable { get; }

    event Action Changed;

    Task InitializeAsync();

    Task ObserveBannerOffsetAsync(ElementReference element);

    Task StopObservingBannerOffsetAsync();

    void OpenSettingsFromFooter();

    void ToggleSettingsExpanded();

    Task AcceptAllAsync();

    Task RejectOptionalAsync();

    Task SavePreferencesAsync(bool analytics, bool diagnostics);

    void ClearOpenedFromFooter();
}
