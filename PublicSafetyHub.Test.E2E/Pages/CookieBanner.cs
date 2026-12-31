using Microsoft.Playwright;

namespace PublicSafetyHub.Test.E2E.Pages;

public sealed class CookieBanner(IPage page)
{
    public ILocator Banner => page.GetByTestId("cookie-banner");

    public Task RejectCookiesAsync()
    {
        return Banner.GetByTestId("cookie-reject-optional").ClickAsync();
    }
}
