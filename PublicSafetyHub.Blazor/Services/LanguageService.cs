using System.Globalization;
using Microsoft.JSInterop;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.Services;

public sealed class LanguageService(IJSRuntime jsRuntime) : ILanguageService
{
    private const string Czech = "cs-CZ";
    private const string English = "en-GB";

    public string Language { get; private set; } = Czech;

    public event Action LanguageChanged;

    public async Task InitializeAsync()
    {
        var storedLanguage = await jsRuntime.InvokeAsync<string>("publicSafetyHubLanguage.read");
        var language = storedLanguage == English ? English : Czech;
        await jsRuntime.InvokeVoidAsync("publicSafetyHubLanguage.apply", language, false);

        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo(Czech);
        ApplyUiCulture(language);
    }

    public async Task ChangeLanguageAsync(string language)
    {
        if (language is not (Czech or English))
        {
            throw new ArgumentOutOfRangeException(nameof(language));
        }

        if (Language == language)
        {
            return;
        }

        await jsRuntime.InvokeVoidAsync("publicSafetyHubLanguage.apply", language, true);
        ApplyUiCulture(language);
        LanguageChanged?.Invoke();
    }

    private void ApplyUiCulture(string language)
    {
        var culture = CultureInfo.GetCultureInfo(language);
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
        Language = language;
    }
}
