using Microsoft.Playwright;
using PublicSafetyHub.Test.E2E.Infrastructure;
using PublicSafetyHub.Test.E2E.Pages;
using Xunit;

namespace PublicSafetyHub.Test.E2E.Tests;

[Collection(nameof(E2ECollection))]
[Trait("Category", "E2E")]
[Trait("Feature", "Cookies")]
public class CookieBannerTests : E2ETestBase
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SetCookieConsent_WhenPageIsReloaded_ShouldKeepBannerHiddenAsync(bool acceptAll)
    {
        var cookieBanner = new CookieBanner(Page);

        await Page.GotoAsync("/");
        await Expect(cookieBanner.Banner).ToBeVisibleAsync();

        var button = acceptAll ? cookieBanner.AcceptAllButton : cookieBanner.RejectOptionalButton;
        await button.ClickAsync();
        await Expect(cookieBanner.Banner).ToBeHiddenAsync();

        await Page.ReloadAsync();

        await Expect(Page.GetByRole(AriaRole.Main)).ToBeVisibleAsync();
        await Expect(cookieBanner.Banner).ToBeHiddenAsync();
    }

    [Fact]
    public async Task OpenSettingsFromFooter_WhenCookiesAreRejected_ShouldDisplayCookiePreferencesAsync()
    {
        var cookieBanner = new CookieBanner(Page);

        await Page.GotoAsync("/");
        await cookieBanner.RejectOptionalButton.ClickAsync();
        await Expect(cookieBanner.Banner).ToBeHiddenAsync();

        await cookieBanner.FooterSettingsButton.ClickAsync();

        await Expect(cookieBanner.Banner).ToBeVisibleAsync();
        await Expect(cookieBanner.SavePreferencesButton).ToBeVisibleAsync();
    }
}
