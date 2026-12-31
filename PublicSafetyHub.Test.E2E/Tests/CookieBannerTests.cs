using Microsoft.Playwright;
using PublicSafetyHub.Test.E2E.Infrastructure;
using PublicSafetyHub.Test.E2E.Pages;
using Xunit;

namespace PublicSafetyHub.Test.E2E.Tests;

public class CookieBannerTests : E2ETestBase
{
    [Fact]
    public async Task RejectOptionalCookies_ShouldKeepBannerHiddenAfterReloadAsync()
    {
        var cookieBanner = new CookieBanner(Page);

        await Page.GotoAsync("/");
        await Expect(cookieBanner.Banner).ToBeVisibleAsync();

        await cookieBanner.RejectCookiesAsync();
        await Expect(cookieBanner.Banner).ToBeHiddenAsync();

        await Page.ReloadAsync();

        await Expect(Page.GetByRole(AriaRole.Main)).ToBeVisibleAsync();
        await Expect(cookieBanner.Banner).ToBeHiddenAsync();
    }
}
