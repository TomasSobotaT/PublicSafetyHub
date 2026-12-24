using Microsoft.JSInterop;
using PublicSafetyHub.Blazor.Enums;
using PublicSafetyHub.Blazor.Models.Cookies;

namespace PublicSafetyHub.Blazor.Services.Interfaces;

public interface ICookieConsentService : IAsyncDisposable
{
    CookieConsentStatus Status { get; }

    CookieConsentDecision Decision { get; }

    bool IsBannerOpen { get; }

    bool IsSettingsExpanded { get; }

    bool OpenedFromFooter { get; }

    bool StorageUnavailable { get; }

    event Action Changed;

    Task<IJSObjectReference> GetModuleAsync();

    Task InitializeAsync();

    void OpenSettingsFromFooter();

    void ToggleSettingsExpanded();

    Task AcceptAllAsync();

    Task RejectOptionalAsync();

    Task SavePreferencesAsync(bool analytics);

    void ClearOpenedFromFooter();
}
